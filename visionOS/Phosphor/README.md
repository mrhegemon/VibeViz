# Phosphor Chandelier on visionOS

This prototype brings the Vibe Vision Phosphor Chandelier to a mixed immersive space with SwiftUI and RealityKit. It uses the Unity scene’s three-tier crystal fixture and fading oscilloscope trails. The demo music plays on loop, and the same audio drives the chandelier’s motion and trails.

![Phosphor Chandelier beside the room controls in Apple Vision Pro Simulator](Preview/room.jpg)

## Controls

1. Choose **Phosphor** or **Prism Fractal**. The question mark explains the selected effect. Tap the speaker to start muted if you prefer. The visuals still respond to the demo.
2. Choose **Open room**. The simulator supplies a synthetic room as passthrough. Select **Small**, **Medium** or **Large** in the **Size** row.
3. Choose **Place here** to keep the preview beside the controls, or pinch near the guide to place the chandelier on a virtual plane at viewing distance. The chandelier stays at that point as you move.
4. Choose **Move** to place it again or **Close room** to return to the setup window.

**Prism Fractal** replaces the trails with three self-similar tetrahedral frames. Bass expands the frames and treble accents the smaller branches. This prototype uses the bundled demo only. The Unity app has a separate audio source picker.

## Run

Install Xcode with a visionOS simulator and XcodeGen. From the repository root, generate the project and open it in Xcode.

```sh
xcodegen generate --spec visionOS/Phosphor/project.yml
open visionOS/Phosphor/VibeVision.xcodeproj
```

Select an Apple Vision Pro simulator and run **VibeVision**. Choose **Open room**. To simulate a gaze-and-pinch, select the pointer interaction mode in Device Hub and click an open spot near the guide. [Apple’s simulator controls](https://developer.apple.com/documentation/xcode/interacting-with-your-visionos-app-in-device-hub)

## Test the room controls

After generating the project, run the **VibeVision** scheme’s UI tests with **Product → Test** on the Apple Vision Pro simulator. The test mutes the demo before entry, verifies that choice in the room, changes sizes and effects, checks both explanations, mutes and unmutes the demo, places the preview, selects **Move** and closes the room. Check free placement separately using the guide.

The audio file is an excerpt from the original score made for the Vibe Vision Quest promo. The prototype uses a separate bundle identifier for simulator testing.

See the [main Vibe Vision README](../../README.md), [VR instruments &amp; Arcane Synth design](../../docs/VR-INSTRUMENTS.md), and [visual direction and shared sessions plan](../../docs/visual-direction.md).
