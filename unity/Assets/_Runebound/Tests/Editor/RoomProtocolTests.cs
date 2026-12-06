using System;
using System.Reflection;
using System.Runtime.ExceptionServices;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Runebound.Tests
{
    public class RoomProtocolTests
    {
        static object Call(string method, params object[] args)
        {
            try { return Type.GetType("Runebound.Net.RoomProtocol, Assembly-CSharp", true).GetMethod(method).Invoke(null, args); }
            catch (TargetInvocationException error) { ExceptionDispatchInfo.Capture(error.InnerException).Throw(); throw; }
        }

        [TestCase("{\"t\":\"ready\"}")]
        [TestCase("{\"t\":\"full\"}")]
        [TestCase("{\"t\":\"left\"}")]
        [TestCase("{\"t\":\"spawn\",\"type\":0,\"x\":0.3,\"y\":0.1}")]
        [TestCase("{\"t\":\"state\",\"hp\":87,\"score\":123,\"left\":117.5,\"m\":[[1,0,0.3,0.25,23,26,0.030555555555555555]]}")]
        [TestCase("{\"t\":\"shot\",\"shape\":[[[-0.25,-0.125],[0.125,0.25]],[[0,0],[0.125,0]]],\"color\":\"#77dfea\",\"x\":0.7,\"y\":0.2}")]
        [TestCase("{\"t\":\"end\",\"win\":true}")]
        public void ReferenceMessagesRoundTripWithoutContractChanges(string json)
        {
            Assert.That(JToken.DeepEquals(JObject.Parse(json), (JObject)Call("Parse", json)), Is.True);
        }

        [TestCase(0)] [TestCase(2)] [TestCase(3)] [TestCase(6)] [TestCase(9)]
        public void OnlyReferenceAttackerPicksAreAccepted(int tier)
        {
            var json = new JObject { ["t"] = "spawn", ["type"] = tier, ["x"] = .5, ["y"] = .45 }.ToString();
            Assert.DoesNotThrow(() => Call("Parse", json));
        }

        [TestCase("{\"t\":\"spawn\",\"type\":1,\"x\":0.5,\"y\":0.1}")]
        [TestCase("{\"t\":\"spawn\",\"type\":false,\"x\":0.5,\"y\":0.1}")]
        [TestCase("{\"t\":\"spawn\",\"type\":0,\"x\":0.5,\"y\":0.46}")]
        [TestCase("{\"t\":\"spawn\",\"type\":0,\"x\":\"0.5\",\"y\":0.1}")]
        [TestCase("{\"t\":\"end\",\"win\":1}")]
        [TestCase("{\"t\":\"state\",\"hp\":100,\"score\":0,\"left\":120,\"m\":[[1,0,0.5,0.1,26,26]]}")]
        [TestCase("{\"t\":\"shot\",\"shape\":[[[0,0],[0.6,0]]],\"color\":\"#77dfea\",\"x\":0.5,\"y\":0.1}")]
        public void InvalidReferencePayloadsFailExplicitly(string json)
        {
            Assert.Throws<FormatException>(() => Call("Parse", json));
        }

        [Test]
        public void DuplicateJsonKeysAndAdditionalMessagesAreRejected()
        {
            Assert.Catch(() => Call("Parse", "{\"t\":\"ready\",\"t\":\"left\"}"));
            Assert.Catch(() => Call("Parse", "{\"t\":\"ready\"}{\"t\":\"left\"}"));
        }

        [Test]
        public void ShotComparisonAcceptsServerIntegerToFloatNormalizationOnly()
        {
            const string original = "{\"t\":\"shot\",\"shape\":[[[-0.125,0],[0.125,0]]],\"color\":\"#77dfea\",\"x\":0.7,\"y\":0.2}";
            var normalized = original.Replace(",0]", ",0.0]");
            Assert.That((bool)Call("EquivalentShot", normalized, original), Is.True);
            Assert.That((bool)Call("EquivalentShot", normalized.Replace("0.125", "0.126"), original), Is.False);
            Assert.That((bool)Call("EquivalentShot", normalized.Replace("#77dfea", "#ffe3a1"), original), Is.False);
            Assert.That((bool)Call("EquivalentShot", normalized.Replace("\"x\":0.7", "\"x\":0.6"), original), Is.False);
        }

        [TestCase("ws://127.0.0.1:8000")]
        [TestCase("ws://192.168.1.10:8000")]
        [TestCase("ws://10.1.2.3:8000")]
        public void DevelopmentLoopbackAndPrivateLanUseExactReferenceEndpoint(string server)
        {
            var uri = (Uri)Call("Endpoint", server, "IUH01", "att", true);
            Assert.That(uri.AbsolutePath, Is.EqualTo("/ws/IUH01")); Assert.That(uri.Query, Is.EqualTo("?role=att"));
        }

        [Test]
        public void ReleaseRejectsPlaintextIncludingLoopback()
        {
            Assert.Throws<ArgumentException>(() => Call("Endpoint", "ws://127.0.0.1:8000", "IUH01", "def", false));
            Assert.DoesNotThrow(() => Call("Endpoint", "wss://example.test", "IUH01", "def", false));
        }

        [Test]
        public void EndpointRejectsCredentialPublicWsAndMalformedRoom()
        {
            Assert.Throws<ArgumentException>(() => Call("Endpoint", "ws://8.8.8.8:8000", "IUH01", "def", true));
            Assert.Throws<ArgumentException>(() => Call("Endpoint", "wss://user:pass@example.test", "IUH01", "def", false));
            Assert.Throws<ArgumentException>(() => Call("Endpoint", "ws://127.0.0.1:8000", "BAD/ROOM", "def", true));
        }

        [Test]
        public void NormalizedCoordinatesMapToSameArenaAtDifferentScreenSizes()
        {
            var center = (Vector3)Call("WorldPosition", .5f, .5f);
            var topLeft = (Vector3)Call("WorldPosition", 0f, 0f);
            Assert.That(center.x, Is.EqualTo(0).Within(.00001)); Assert.That(center.z, Is.EqualTo(0).Within(.00001));
            Assert.That(topLeft.x, Is.EqualTo(-.3f).Within(.00001)); Assert.That(topLeft.z, Is.EqualTo(.45f).Within(.00001));
        }
    }
}
