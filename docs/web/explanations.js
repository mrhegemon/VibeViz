// These mappings describe the browser renderers, which differ from the native scenes.
export const EXPLANATIONS = {
  chandelier: {
    shape: 'Three spinning rings carry glass pendants. Fainter copies of each ring trail behind it.',
    sound: 'Bass widens the rings. The sound wave bends their edges, and stronger frequencies pull individual pendants lower.',
    watch: 'Follow the middle tier. It turns against the other two.',
  },
  pulsar: {
    shape: 'Each ridge records a moment of sound. The thick line is the newest of 52 snapshots.',
    sound: 'Each line runs from low to high frequencies. Louder bands lift peaks along a gently rolling mountain shape.',
    watch: 'Play a short chord and follow its peaks as the older lines fade.',
  },
  mobius: {
    shape: 'Fine strands of light loop through a half twist to form a Möbius strip.',
    sound: 'Bass expands the whole loop. Each section bulges a little more when its own range of frequencies gets louder.',
    watch: 'Drag to turn the ribbon and trace an edge through the twist.',
  },
  laser: {
    shape: 'A stack of neon gates grows toward you as beams fan out from a distant point.',
    sound: 'Stronger frequencies brighten individual beams and widen the gates they control. The flight speed stays steady.',
    watch: 'Look near the corners to see the sides of the gates flex.',
  },
  crown: {
    shape: 'A rotating crown arranges 48 bars in a circle, from the lowest sounds to the highest.',
    sound: 'Each bar rises with the strength of its own frequency band. Bass also pushes the whole circle outward.',
    watch: 'Try the Kick and Hat pads in turn. Look for different clusters of tall bars.',
  },
  vinyl: {
    shape: 'A glowing needle hovers over 88 grooves on a spinning record.',
    sound: 'Bass lights the grooves near the label. Treble lights the outer edge. Each groove ripples with the shape of the sound wave.',
    watch: 'Look for the light at the tip of the needle to grow on a cymbal hit.',
  },
  radar: {
    shape: 'A rotating beam lights up fixed dots on a radar dial. Each dot fades as the beam moves on.',
    sound: 'Stronger frequencies make dots bigger and brighter. The same 48 bands stretch the tick marks in each quarter of the dial.',
    watch: 'Pick a large blip and watch it light up again on the next pass.',
  },
  totem: {
    shape: 'A stack of 49 rings wraps around a bright spine. Sparks drift up around it.',
    sound: 'Bass shapes the lower rings and treble shapes the upper ones. As a band gets louder, its rings widen and grow eight ripples.',
    watch: 'Drag up or down to look along the spine and see the ripples more clearly.',
  },
  ducks: {
    shape: 'Five ducks ride the same moving lines that draw the water beneath them.',
    sound: 'Low sounds raise taller waves on the left and high sounds on the right. Bass widens the wake around each duck.',
    watch: 'Drag across the water near a duck to send ripples under it.',
  },
  mandel: {
    shape: 'Thousands of dots trace a Mandelbulb, a 3D fractal built by repeating a mathematical rule.',
    sound: 'Bass swells the whole shell. Different frequency bands push patches of dots outward and make them brighter.',
    watch: 'Compare the pulsing shell with the three steady orbits around it.',
  },
  marble: {
    shape: 'Sixteen ribbons spiral out from the center. Each turns at a slightly different speed.',
    sound: 'Each ribbon thickens and bends sideways as its frequency band gets louder. Bass stretches all the spirals outward.',
    watch: 'Tilt the view to see the ribbons twist past one another at different heights.',
  },
  meadow: {
    shape: 'Glowing stems sway in waves. The tiny lights at their tips shed drifting sparks.',
    sound: 'Bass makes stems on the left grow taller and glow brighter. Higher sounds do the same farther to the right.',
    watch: 'Press near the tips to pull them closer. Release to push them away.',
  },
};

export const XR_EXPLANATION = {
  shape: 'In WebXR, 14 rings of light spin around you. Neighboring rings turn in opposite directions.',
  sound: 'Each ring has 48 lights. Each light moves outward as its frequency band grows louder. Bass expands all the rings together.',
  watch: 'Look up and compare the faster upper rings with the slower ones below.',
};
