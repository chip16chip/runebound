"""M0 library/runtime checks only; this is not RUNEBOUND's ML model or API."""

from __future__ import annotations

import asyncio
import importlib.metadata
import json
import sys
from pathlib import Path

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt
import numpy as np
import httpx
import pymysql
from fastapi import FastAPI
from scipy.spatial.distance import cdist
from sklearn.neighbors import KNeighborsClassifier
from sqlalchemy import create_engine, text


def main() -> None:
    assert sys.prefix != sys.base_prefix, "Use the project .venv Python"
    matrix = np.array([[0.0, 0.0], [1.0, 1.0], [9.0, 9.0], [10.0, 10.0]])
    assert np.isfinite(cdist(matrix, matrix)).all()
    # Four synthetic numbers exercise the installed native libraries only.
    classifier = KNeighborsClassifier(n_neighbors=1).fit(matrix, [0, 0, 1, 1])
    assert classifier.predict([[0.5, 0.5], [9.5, 9.5]]).tolist() == [0, 1]

    app = FastAPI(title="M0 dependency check")

    @app.get("/health")
    def health() -> dict[str, str]:
        return {"status": "ok", "scope": "environment-only"}

    async def check_asgi() -> None:
        async with httpx.AsyncClient(
            transport=httpx.ASGITransport(app=app), base_url="http://m0.test"
        ) as client:
            response = await client.get("/health")
            assert response.status_code == 200
            assert response.json()["scope"] == "environment-only"

    asyncio.run(check_asgi())

    with create_engine("sqlite+pysqlite:///:memory:").connect() as connection:
        assert connection.execute(text("SELECT 1")).scalar_one() == 1
    assert create_engine("mysql+pymysql://").dialect.name == "mysql"

    figure, axis = plt.subplots(figsize=(2, 2))
    axis.plot([0, 1], [0, 1])
    figure.canvas.draw()
    plt.close(figure)

    report = {
        "scope": "M0 environment only; no game API/model/cloud acceptance",
        "python": sys.version.split()[0],
        "venv": True,
        "checks": {
            "numpy_scipy_native": "PASS",
            "sklearn_native": "PASS",
            "fastapi_asgi_request": "PASS",
            "sqlalchemy_sqlite": "PASS",
            "matplotlib_headless": "PASS",
            "mysql_driver_import": "PASS",
            "sqlalchemy_mysql_dialect": "PASS",
        },
        "versions": {
            package: importlib.metadata.version(package)
            for package in (
                "fastapi", "uvicorn", "numpy", "scipy", "scikit-learn",
                "matplotlib", "joblib", "SQLAlchemy", "PyMySQL",
                "alembic", "httpx", "pytest", "python-dotenv",
            )
        },
    }
    output = Path(__file__).resolve().parents[1] / "evidence/local/python-latest.json"
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text(json.dumps(report, indent=2), encoding="utf-8")
    print(json.dumps(report, indent=2))


if __name__ == "__main__":
    main()
