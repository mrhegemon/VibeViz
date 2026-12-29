using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using XrMusicViz.Visuals;

namespace XrMusicViz.Tests
{
    public sealed class RoomSurfaceVisualTests
    {
        [TestCase(0f, 1f)]   // Table seen from above.
        [TestCase(90f, -1f)] // Wall seen from behind its reported normal.
        public void SurfaceUsesWorldCenterOnceAndFacesViewer(float pitch, float side)
        {
            var origin = new GameObject("Tracking origin");
            try
            {
                origin.transform.SetPositionAndRotation(new Vector3(2f, 0.1f, -1f), Quaternion.Euler(0f, 35f, 0f));
                var plane = new GameObject("Detected surface").AddComponent<ARPlane>();
                plane.transform.SetParent(origin.transform, false);
                var pose = new Pose(new Vector3(1f, 0.8f, 2f), Quaternion.Euler(pitch, 25f, 0f));
                plane.transform.SetLocalPositionAndRotation(pose.position, pose.rotation);

                // Supply the off-centre bounds normally assigned by AR Foundation's internal tracker.
                var offset = new Vector2(0.2f, -0.1f);
                var data = new BoundedPlane(new TrackableId(1, 2), TrackableId.invalidId, pose,
                    offset, Vector2.one, pitch == 0f ? PlaneAlignment.HorizontalUp : PlaneAlignment.Vertical,
                    TrackingState.Tracking, System.IntPtr.Zero, PlaneClassifications.None);
                var setData = typeof(ARTrackable<BoundedPlane, ARPlane>).GetMethod(
                    "SetSessionRelativeData", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(setData, Is.Not.Null);
                setData.Invoke(plane, new object[] { data });
                Assert.That(RoomSurfaceVisual.Usable(plane), Is.True);

                Vector3 center = plane.transform.position + plane.transform.right * offset.x
                    + plane.transform.forward * offset.y;
                Vector3 normal = plane.transform.up * side;
                var eye = new GameObject("Viewer");
                eye.transform.SetParent(origin.transform, false);
                eye.transform.position = center + normal;
                Pose surface = RoomSurfaceVisual.SurfacePose(plane, eye.AddComponent<Camera>());
                Assert.That(Vector3.Distance(surface.position, center), Is.LessThan(0.0001f));
                Assert.That(Vector3.Dot(surface.rotation * Vector3.up, normal), Is.GreaterThan(0.9999f));

                var refined = new BoundedPlane(data.trackableId, TrackableId.invalidId, pose, offset,
                    new Vector2(1f, 0.1f), data.alignment, TrackingState.Tracking, System.IntPtr.Zero, PlaneClassifications.None);
                setData.Invoke(plane, new object[] { refined });
                Assert.That(RoomSurfaceVisual.Usable(plane), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(origin);
            }
        }
    }
}
