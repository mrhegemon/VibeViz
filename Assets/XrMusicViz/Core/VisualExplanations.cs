using System.Collections.Generic;

namespace XrMusicViz.Core
{
    /// <summary>Short listening guides for the native renderers, keyed by their catalog names.</summary>
    public static class VisualExplanations
    {
        static readonly Dictionary<string, string> ByName = new Dictionary<string, string>
        {
            // Spectrum
            { "Crown Bars", "The spikes rise with bass at the back and treble at the front. Watch two sparks race around the crown and meet on a kick." },
            { "Multi-Ring Spectrum", "Four curved tiers step up from bass in front to treble at the back. Each bar follows a narrow range of sound, and its tip marks the recent peak." },
            { "Pillar Field", "Each circle of pillars repeats the sound from a moment earlier. Follow a bass hit as it lights the central beacon and rolls out to the rim." },
            { "Radial Bars", "The sun has 96 rays, with bass at the bottom and treble at the top. When a ray shrinks, its bead lingers at the loudest point before falling." },
            { "Spectrogram Canopy", "The dome carries a short history of the music from its center to the rim. A single note leaves a trail, while a bass beat lights a whole ring." },
            { "Spectrogram Panel", "Each bar measures a band of sound. Its color travels up the wall, showing about four seconds of sound with the oldest at the top." },
            { "Synthwave Canopy", "Twin mountain ranges mirror the music. Treble raises the roadside hills, bass lifts the distant peaks and a kick swells the sun." },
            { "Hard-Cut Burst", "Watch 48 shards form an iris, twin wheels and more. A strong bass beat can trigger a switch, while softer kicks send out fading rings." },
            { "Kaleidoscope Fan", "One wedge of colored glass repeats in 12 mirror images. A kick sends a star of light across the fan and high notes make the shards glitter." },
            { "Skyline Equalizer", "Read the skyline from bass on the left to treble on the right. Each tower lights from the bottom up as its part of the music gets louder." },
            { "Crystal Garden", "Low sounds feed the crystals at the center of the spiral and high sounds feed those at the rim. A floating tip marks each crystal's recent peak." },
            { "Room Surfaces", "Bars grow from real surfaces or a virtual floor and walls. Each row runs from bass to treble, with louder sounds reaching farther." },
            { "Light EQ", "Each spoke grows with a different slice of the music. Watch the gap in the middle widen when the bass rises, pushing all 32 spokes outward." },
            { "Vinyl Grooves", "Fresh grooves form at the rim and move inward. The tonearm swings as the balance shifts between low and high notes." },
            { "Radar Sweep", "The beam leaves a fading snapshot of the music on each spoke. Beats mark dots farther out when high notes dominate." },

            // Waves
            { "Ripple Terrain", "Bass raises the spire in the middle of this landscape. Compare the broad rings from kicks with the thinner, faster ones from midrange hits." },
            { "Dual-Hub Wave Bridge", "A mirrored sound wave stretches between two glowing portals. Follow the thick strand for low sounds and the fine, jagged threads for high ones." },
            { "Jagged Neon Ribbons", "Five ridges run from kick drums at the bottom to hi-hats at the top. A fresh hit appears in the middle and travels out toward both ends." },
            { "Spiral Ribbons", "Three ribbons twist into an hourglass, one each for bass, mids and treble. Watch a loud note bulge at the top and slide down its own spiral." },
            { "Tiered Halos", "Seven halos hang in tiers, from a small treble ring above to a wide bass ring below. A kick makes them bounce in turn from top to bottom." },
            { "Circular Wave Halo", "The inner loop mirrors the live sound wave into a circle. Fainter copies spread outward until a kick lights the dotted rim." },
            { "Sphere Wave Cage", "A wire globe bulges at the equator for bass and at the poles for treble. A kick sends a bright ridge up the globe from bottom to top." },
            { "Wave Curtain", "Bass shakes the middle of a beaded curtain and treble shakes the sides. Each ripple takes about a second to reach the bottom." },
            { "Aurora Ribbon Bloom", "Bass shapes eight outer veils and treble shapes six inner ones. A kick lights the heart of the flower and sends color up every veil." },
            { "Aurora Veil", "Three curtains of light wrap around you. Bass lifts the middle, midrange sounds shake the lower edge and high notes scatter sparks along it." },
            { "Ripple Pool", "Waves overlap in a bowl of light. A kick drops a large wave in the center, while mids and highs make smaller ripples farther out." },
            { "Silk Waves", "Look for two scales of movement in the woven strands. Midrange sounds deepen the wide folds, while high notes add fine ripples and glints." },
            { "Phosphor Scope", "The bright line traces the sound wave across curved glass. A steady tone holds its shape while older traces fade behind it, revealing small changes." },
            { "Halftone Pulse", "Printed dots form a mountain and a striped sun. Bass raises the center peak, midrange sounds lift the slopes and kicks ripple out from the sun." },
            { "Ink Marble", "Two whirlpools twist six colors of ink into long bands. A bass hit drops a blot that pushes them aside and dissolves in about two seconds." },
            { "Rotating Corridor", "The same sound wave bends around 18 rings to form a tunnel. Bass widens the rings and a shift toward higher notes speeds up the spin." },
            { "Morph Wire", "The wire globe can take two other shapes. Bass pulls it toward a box, high notes pull it into a ring and the midrange sets how fast it turns." },
            { "Flow Warp", "Each point on the loop starts where the last frame left it. The sound wave nudges the points sideways, mids spin them and bass pulls them inward." },
            { "Pulsar Ridge", "The front ridge runs from low notes on the left to high notes on the right. Louder sounds make taller peaks that drift back into the distance." },
            { "Mobius Ridge", "A half twist gives this ribbon a single continuous edge. Louder sounds lift ridges across its strands, while bass widens the entire loop." },

            // Light
            { "Orbital Particle Orb", "Three tilted belts circle a glowing shell of particles. Bass lights its equator, treble lights its poles and a kick pushes the shell open." },
            { "Pulse Starburst", "Needles of light point out from a hot core. Kicks extend the spikes around the middle, while sharp high sounds make the ones at the poles jump." },
            { "Bloom Nova", "Loops of light arch over the surface of a star. Bass raises the tallest arches near the bottom and each kick launches a flare from the edge." },
            { "Stem Band Layers", "Read from the bottom up. Bass builds a wall of light, the midrange shapes a braid above it and the highest notes raise a crown of needles." },
            { "Feedback Trail Vortex", "Six spiral arms carry the sound down a funnel in pairs for bass, mids and treble. Follow a new sound from the wide mouth into the distance." },
            { "Particle Cascade Canopy", "A fountain splits into 32 streams that fall like willow branches. As one range of notes gets louder, its stream arcs higher, wider and brighter." },
            { "Spiral Galaxy", "Stars orbit fastest near the core. Bass lifts the inner stars, treble lifts the outer ones and a kick sends a ring through both." },
            { "Resonance Orb", "Watch how the sphere changes shape. Bass inflates the whole orb, midrange hits raise broad petals and treble adds fine ripples." },
            { "Portal Rings", "Nested circles sharpen into stars as their notes get louder. Bass shapes the nearest rings, treble shapes the deepest and kicks send light inward." },
            { "Mandala", "A lotus pattern repeats twelve times around a dome. Midrange sounds open the petals, high notes light their tips and kicks swell the rings." },
            { "Beat Fireworks", "Watch the bursts above the fountains. Bass opens large shells, midrange hits pop smaller rings and high sounds trigger a fine crackle." },
            { "Laser Hall", "Three fans of laser beams sweep through the room. Kicks spread the fans, mids light the crossings and treble sends dots along the beams." },
            { "Flow Storm", "Trails of light curl into three whirlpools. Kicks speed up the flow, mids tighten the spirals and highs bring out the finest lines." },
            { "Electric Star", "The points of a spinning star stretch with different parts of the music. Treble speeds up the spin and a beat nudges the whole outline outward." },
            { "Cosmic Gate", "Short streaks pass through the center of seven rings. Louder passages spread the rings apart, and a beat gives the opening an extra push." },
            { "Tesla Magi", "The sound wave bends electric arcs between eight moving points. A sharp treble hit makes the arcs skip two neighbors and jump across the loop." },
            { "Flashlights", "Twelve beams sweep out from a common center. Each beam grows longer and changes color as its own range of frequencies gets louder." },

            // Fractals
            { "Aestrethra", "Repeated mirror folds carve smaller chambers inside a cavern. Bass changes the size of each copy and midrange sounds twist the folds." },
            { "Mandelbulb", "Look for tiny lobes growing on larger ones. Midrange and high notes change how the shape repeats, making the lobes split and shift." },
            { "Mandelbox", "Folding space back through a box over and over creates rooms inside rooms. Strong bass packs the folds tighter and beats brighten their edges." },
            { "Julia Orb", "Look for curls within curls on the orb. Low, middle and high notes each change a different number in the rule that shapes the surface." },

            // Creatures
            { "Filament Meadow", "Bass lifts the central blades and treble lights buds at the rim. A kick rolls through the meadow, bending grass and tossing pollen." },
            { "Crimson Branch", "Five main branches fan out as the midrange grows louder. Follow a kick from the glowing pool up the branches to the tiny lights at their tips." },
            { "Tendril Quartet", "Four jellyfish share the music, with the largest listening for bass. A hit in each one's range squeezes its bell and sends it swimming upward." },
            { "Lumen Trail", "Five lights draw ribbons for five ranges of notes. A sudden hit makes its light dart, while a kick sends a glint down all five trails." },
            { "Wire Terrain", "Bass raises the center of each ridge and treble lights its flanks. Follow a beat from the nearest ridge toward the horizon." },
            { "Neural Veil", "Glowing cells pass signals across a curved net. Kicks start a signal in the center, while midrange hits start one at the rim." },
            { "Tónandi Grove", "A meadow, coral, jellyfish and drifting lights share the same space. A kick sends a ring across the ground and each creature responds as it arrives." },
            { "Spore Flock", "Five small cells orbit each large one. Bass drives the large cells and a kick sends a wave through the colony, swelling each cell in turn." },
            { "Lantern School", "Paper lanterns swim in a figure eight. Kicks lift the whole school, while a midrange hit sends a glow from the leader to the last lantern." },
            { "Kite Swarm", "Diamond kites fan out on strings from a single point. Kicks lift them like gusts, mids flutter the ribbons and treble lights the bows." },
            { "Firefly Drift", "Each firefly blinks at its own pace. A kick sets off a wave of brighter flashes that spreads from one swarm across the meadow." },
            { "Wave Ducks", "Each duck tilts to follow the slope of a wave made from recent sound. A beat makes some ducks hop, and stronger bass sends them higher." },

            // Mobiles
            { "Crystal Drops", "Three tiers of hanging crystals sink and brighten with the music, from bass inside to treble outside. A kick bounces the center pendant first." },
            { "Helix Lanterns", "A twisting ladder runs from low notes at its foot to highs at the top. Each rung grows inward from both ends as its notes get louder." },
            { "Pendulum Crown", "The long pendulums swing more slowly than the short ones, so waves travel around the crown. A kick throws all the beads outward together." },
            { "Arc Lattice", "Crossing arcs weave a lantern between two rings. Mids round out its narrow waist and a kick sends light spiraling down the arcs to the lower ring." },
            { "Lotus Canopy", "The lotus opens from the outside in. Bass moves the outer petals, mids move the middle layer and high sounds lift pollen from the heart." },
            { "Comet Halo", "Twelve comets circle a small sun on three tilted paths. Bass lights the outer orbit, mids the middle one and treble the inner one." },
            { "Rain Veil", "A curtain of rain traces bass in the middle and treble at the sides. Louder notes lengthen the streaks and a kick sends a splash across the bottom." },
            { "Gyro Gimbal", "Three rings pivot around a spinning core. Follow the outer ring for bass, the middle ring for mids and the inner one for high notes." },
            { "Constellation Mobile", "Six hanging constellations redraw themselves in pairs. Watch Orion and the Plough for bass, or Cassiopeia and the Lyre for treble." },
            { "Chroma Flower", "Glass petals stretch and brighten in matching pairs. A kick tips the outer petals forward and mids send a wave around the middle layer." },
            { "Phosphor Chandelier", "Three tilted loops trace the live sound wave around the crystals. Older traces fade behind them as each bass beat sets the pendant bouncing." },
            { "Spectral Totem", "Each ring repeats the music on four sides of a tower. Older rings climb the spine and stronger midrange sounds speed up the spin." }
        };

        public static string For(string name) =>
            name != null && ByName.TryGetValue(name, out string description) ? description : string.Empty;
    }
}
