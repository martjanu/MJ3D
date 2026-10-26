using System;
using Ashvale.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Ashvale.Tests
{
    public class EventBusTests
    {
        struct Ping { public int n; }

        int got;
        void Count(Ping p) => got += p.n;
        void Throw(Ping p) => throw new InvalidOperationException("broken listener");
        void Leave(Ping p) => EventBus.Unsubscribe<Ping>(Leave);

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<Ping>(Count); EventBus.Unsubscribe<Ping>(Throw); EventBus.Unsubscribe<Ping>(Leave);
            got = 0;
        }

        [Test]
        public void AThrowingHandler_DoesNotStopTheOthers()
        {
            EventBus.Subscribe<Ping>(Throw);
            EventBus.Subscribe<Ping>(Count);
            LogAssert.Expect(LogType.Exception, "InvalidOperationException: broken listener");
            EventBus.Publish(new Ping { n = 3 });
            Assert.AreEqual(3, got);
        }

        [Test]
        public void UnsubscribingDuringPublish_IsSafe_AndSticks()
        {
            EventBus.Subscribe<Ping>(Leave);
            EventBus.Subscribe<Ping>(Count);
            EventBus.Publish(new Ping { n = 1 });
            EventBus.Publish(new Ping { n = 1 });
            Assert.AreEqual(2, got);
            EventBus.Unsubscribe<Ping>(Count);
            EventBus.Publish(new Ping { n = 1 });
            Assert.AreEqual(2, got);
        }
    }
}
