from uuid import uuid4

from fastapi.testclient import TestClient
import pytest
from sqlalchemy import create_engine
from sqlalchemy.pool import StaticPool
from starlette.websockets import WebSocketDisconnect

from backend.database import Database
from backend.main import RoomManager,create_app
from backend.tests.ws_helpers import websocket


@pytest.fixture
def client():
    engine=create_engine("sqlite+pysqlite:///:memory:",connect_args={"check_same_thread":False},poolclass=StaticPool)
    with TestClient(create_app(database=Database(engine))) as test_client:
        yield test_client
    engine.dispose()


def pair(client,room="TEST1"):
    return websocket(client,f"/ws/{room}?role=def"),websocket(client,f"/ws/{room}?role=att")


def test_ready_duplicate_role_relay_and_left(client):
    defense,attack=pair(client)
    with defense as defender:
        with attack as attacker:
            assert defender.receive_json()=={"t":"ready"}
            assert attacker.receive_json()=={"t":"ready"}
            with websocket(client,"/ws/TEST1?role=def") as duplicate:
                assert duplicate.receive_json()=={"t":"full"}
            spawn={"t":"spawn","type":0,"x":0.5,"y":0.1}
            attacker.send_json(spawn)
            assert defender.receive_json()==spawn
            state={"t":"state","hp":100,"score":0,"left":119.5,"m":[[1,0,0.5,0.1,26,26,22/720]]}
            defender.send_json(state)
            assert attacker.receive_json()==state
            shot={"t":"shot","shape":[[[-0.1,-0.1],[0.1,0.1]]],"color":"#77dfea","x":0.5,"y":0.1}
            defender.send_json(shot)
            assert attacker.receive_json()==shot
            defender.send_json({"t":"end","win":True})
            assert attacker.receive_json()=={"t":"end","win":True}
        assert defender.receive_json()=={"t":"left"}
    assert not client.app.state.room_manager.rooms


@pytest.mark.parametrize("url",["/ws/invalid.room?role=def","/ws/ROOM?role=invalid","/ws/TOOLONGROOM123?role=def"])
def test_invalid_join_does_not_allocate_rooms(client,url):
    with websocket(client,url) as socket:
        assert socket.receive_json()=={"t":"full"}
    assert not client.app.state.room_manager.rooms


@pytest.mark.parametrize("message",[
    {"t":"spawn","type":1,"x":0.5,"y":0.1},
    {"t":"spawn","type":False,"x":0.5,"y":0.1},
    {"t":"spawn","type":0,"x":0.5,"y":0.46},
    {"t":"spawn","type":0,"x":"0.5","y":0.1},
    {"t":"state","hp":100,"score":0,"left":100,"m":[]},
])
def test_attacker_rejects_invalid_or_wrong_role_messages(client,message):
    defense,attack=pair(client)
    with defense as defender,attack as attacker:
        defender.receive_json(); attacker.receive_json()
        attacker.send_json(message)
        with pytest.raises(WebSocketDisconnect) as error: attacker.receive_json()
        assert error.value.code==1008
        assert defender.receive_json()=={"t":"left"}


def test_energy_is_checked_on_server(client):
    defense,attack=pair(client)
    with defense as defender,attack as attacker:
        defender.receive_json(); attacker.receive_json()
        for _ in range(5):
            attacker.send_json({"t":"spawn","type":0,"x":0.5,"y":0.1})
            assert defender.receive_json()["t"]=="spawn"
        # The sixth summon has no energy: it is dropped (not relayed), and the match goes on.
        attacker.send_json({"t":"spawn","type":0,"x":0.5,"y":0.1})
        defender.send_json({"t":"end","win":True})
        assert attacker.receive_json()=={"t":"end","win":True}


def test_energy_regenerates_with_room_clock():
    from backend.main import Room,Spawn
    clock=[0.0]
    manager=RoomManager(clock=lambda:clock[0])
    room=Room(started=True)
    message=Spawn(t="spawn",type=9,x=0.5,y=0.1)
    assert manager.accept_message(room,"att",message)
    assert not manager.accept_message(room,"att",message)
    clock[0]=9
    assert not manager.accept_message(room,"att",message)
    assert room.energy==pytest.approx(9.9)
    clock[0]=9.2
    assert manager.accept_message(room,"att",message)


@pytest.mark.parametrize("tier,cost",[(0,2),(2,3),(3,4),(6,6),(9,10)])
def test_summon_cost_matches_game_rules(tier,cost):
    from backend.main import Room,Spawn
    manager=RoomManager(clock=lambda:0.0)
    room=Room(started=True,energy=cost)
    assert manager.accept_message(room,"att",Spawn(t="spawn",type=tier,x=0.5,y=0.0))
    assert room.energy==pytest.approx(0)


def test_bigger_monsters_must_be_summoned_further_back():
    from pydantic import ValidationError
    from backend.main import Spawn
    assert Spawn(t="spawn",type=0,x=0.5,y=0.45).y==0.45
    assert Spawn(t="spawn",type=9,x=0.5,y=0.225).y==0.225
    with pytest.raises(ValidationError): Spawn(t="spawn",type=9,x=0.5,y=0.3)
    with pytest.raises(ValidationError): Spawn(t="spawn",type=6,x=0.5,y=0.45)


def test_room_limit(client):
    client.app.state.room_manager.maximum=1
    with websocket(client,"/ws/FIRST?role=def"):
        with websocket(client,"/ws/SECOND?role=att") as socket:
            assert socket.receive_json()=={"t":"full"}


def test_api_validation_idempotency_conflict_and_latest_twenty(client):
    payload={"id":str(uuid4()),"room":"TEST1","mode":"multiplayer","winner":"def","score":25,"wave":1,"gate_hp":100,"duration_s":120.1}
    assert client.post("/api/runs",json=payload).status_code==201
    duplicate=client.post("/api/runs",json=payload)
    assert duplicate.status_code==200 and duplicate.json()["created"] is False
    assert client.post("/api/runs",json={**payload,"score":99}).status_code==409
    assert client.post("/api/runs",json={**payload,"gate_hp":101}).status_code==422
    for score in range(21):
        assert client.post("/api/runs",json={**payload,"id":str(uuid4()),"score":score}).status_code==201
    assert len(client.get("/api/runs").json()["runs"])==20


def test_database_unavailable_does_not_break_rooms():
    with TestClient(create_app(database=Database())) as client:
        payload={"id":str(uuid4()),"mode":"offline","winner":"def","score":0,"wave":1,"gate_hp":100,"duration_s":1.0}
        assert client.post("/api/runs",json=payload).status_code==503
        assert client.get("/api/runs").status_code==503
        assert client.get("/health").json()["ok"] is True
        defense,attack=pair(client)
        with defense as defender,attack as attacker:
            assert defender.receive_json()=={"t":"ready"}
            assert attacker.receive_json()=={"t":"ready"}


def test_server_closes_idle_websocket_after_configured_timeout():
    with TestClient(create_app(database=Database(),receive_timeout=0.05)) as client:
        with websocket(client,"/ws/IDLE?role=def") as socket:
            with pytest.raises(WebSocketDisconnect) as error:
                socket.receive_json()
            assert error.value.code==1001
    assert not client.app.state.room_manager.rooms


def test_client_websocket_wait_has_deadline(client):
    # A lone defender gets no ready message. The test client must fail promptly.
    with websocket(client,"/ws/WAIT?role=def",timeout=0.05) as socket:
        with pytest.raises(TimeoutError):
            socket.receive_json()


def test_status_counts_players_and_masks_room_codes(client):
    assert client.get("/api/status").json()=={"rooms":0,"players":0,"playing":0,"list":[]}
    with websocket(client,"/ws/ABCDE?role=def") as defender:
        status=client.get("/api/status").json()
        assert (status["rooms"],status["players"],status["playing"])==(1,1,0)
        assert status["list"][0]["room"]=="AB***" and status["list"][0]["state"]=="waiting"
        with websocket(client,"/ws/ABCDE?role=att") as attacker:
            defender.receive_json(); attacker.receive_json()
            status=client.get("/api/status").json()
            assert (status["rooms"],status["players"],status["playing"])==(1,2,1)
            assert status["list"][0]["roles"]==["att","def"]
            assert client.get("/health").json()["players"]==2
            assert "ABCDE" not in client.get("/api/status").text
    assert client.get("/api/status").json()["players"]==0


def test_status_page_is_html(client):
    page=client.get("/status")
    assert page.status_code==200 and page.headers["content-type"].startswith("text/html")
    assert "/api/status" in page.text and page.headers["cache-control"]=="no-store"


def test_room_lookup_for_join_by_code(client):
    assert client.get("/api/rooms/NOPE1").status_code==404
    assert client.get("/api/rooms/bad.code").status_code==422
    with websocket(client,"/ws/K7M2P?role=att") as attacker:
        found=client.get("/api/rooms/k7m2p").json()
        assert found=={"code":"K7M2P","free":"def","started":False,"ended":False}
        with websocket(client,"/ws/K7M2P?role=def") as defender:
            attacker.receive_json(); defender.receive_json()
            assert client.get("/api/rooms/K7M2P").json()["free"] is None
    assert client.get("/api/rooms/K7M2P").status_code==404


def test_bye_frees_the_seat_and_tells_the_opponent_at_once(client):
    # 12/12/2026: a phone on 4G leaving a match; its close frame reached the server late, the opponent waited.
    defense,attack=pair(client,"BYE22")
    with defense as defender:
        with attack as attacker:
            defender.receive_json(); attacker.receive_json()
            defender.send_json({"t":"bye"})
            assert attacker.receive_json()=={"t":"left"}
            assert "def" not in client.app.state.room_manager.rooms["BYE22"].players


def test_rematch_with_the_same_code_after_a_finished_match(client):
    # 12/12/2026: both players press "Chơi lại" after a match; the second join used to get "full".
    defense,attack=pair(client,"REM22")
    with defense as defender:
        with attack as attacker:
            defender.receive_json(); attacker.receive_json()
            defender.send_json({"t":"end","win":False})
            assert attacker.receive_json()=={"t":"end","win":False}
            attacker.send_json({"t":"bye"})
            assert defender.receive_json()=={"t":"left"}
            assert client.get("/api/rooms/REM22").status_code==404
            # The attacker is back first while the defender's old socket is still open.
            with websocket(client,"/ws/REM22?role=att") as attacker2:
                assert client.get("/api/rooms/REM22").json()["free"]=="def"
                with websocket(client,"/ws/REM22?role=def") as defender2:
                    assert attacker2.receive_json()=={"t":"ready"}
                    assert defender2.receive_json()=={"t":"ready"}
                    spawn={"t":"spawn","type":0,"x":0.5,"y":0.1}
                    attacker2.send_json(spawn)
                    assert defender2.receive_json()==spawn
    assert not client.app.state.room_manager.rooms
