using NUnit.Framework;
using XrMusicViz.App;
using Action = XrMusicViz.App.AndroidXrScenePermission.Action;

namespace XrMusicViz.Tests
{
    public sealed class AndroidXrScenePermissionTests
    {
        [Test]
        public void OtherVisualsNeverRequestOrTrackPlanes()
        {
            var policy = new AndroidXrScenePermission { HandRequestFinished = true };
            Assert.That(policy.Evaluate(false), Is.EqualTo(Action.Off));
            Assert.That(policy.Evaluate(true), Is.EqualTo(Action.Off));
            policy.RoomSurfacesActive = true;
            Assert.That(policy.Evaluate(false), Is.EqualTo(Action.Request));
        }

        [Test]
        public void RestoredRoomWaitsForHandPromptAndDoesNotRepromptAfterDenial()
        {
            var policy = new AndroidXrScenePermission { RoomSurfacesActive = true };
            Assert.That(policy.Evaluate(false), Is.EqualTo(Action.Off));
            policy.HandRequestFinished = true;
            Assert.That(policy.Evaluate(false), Is.EqualTo(Action.Request));
            Assert.That(policy.Evaluate(false), Is.EqualTo(Action.Off));
            policy.RoomSurfacesActive = false;
            Assert.That(policy.Evaluate(false), Is.EqualTo(Action.Off));
            policy.RoomSurfacesActive = true;
            Assert.That(policy.Evaluate(false), Is.EqualTo(Action.Off));
            Assert.That(policy.Evaluate(true), Is.EqualTo(Action.Track));
        }

        [Test]
        public void LateGrantDefersTrackingUntilRoomIsActiveAndRevocationStopsIt()
        {
            var policy = new AndroidXrScenePermission { RoomSurfacesActive = true, HandRequestFinished = true };
            Assert.That(policy.Evaluate(false), Is.EqualTo(Action.Request));
            policy.RoomSurfacesActive = false;
            Assert.That(policy.Evaluate(true), Is.EqualTo(Action.Off));
            policy.RoomSurfacesActive = true;
            Assert.That(policy.Evaluate(true), Is.EqualTo(Action.Track));
            Assert.That(policy.Evaluate(false), Is.EqualTo(Action.Off));
        }

        [Test]
        public void ExistingSceneGrantNeedsNoHandPermission()
        {
            var policy = new AndroidXrScenePermission { RoomSurfacesActive = true };
            Assert.That(policy.Evaluate(true), Is.EqualTo(Action.Track));
            policy.HandRequestFinished = true;
            Assert.That(policy.Evaluate(false), Is.EqualTo(Action.Off));
        }
    }
}
