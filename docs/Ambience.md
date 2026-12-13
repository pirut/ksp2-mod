# Farbound audio, captions and reflected light

Open **Farbound → Audio** to choose sounds, captions and exterior lighting. All options start off. Your choices last until you quit KSP. The editor and flight options operate independently.

| Control | What changes | KSP volume setting |
| --- | --- | --- |
| Connection sounds | Distinct short clicks for stack and surface attachments, a root change and detaching a part in the VAB or SPH. Rapid symmetry events can share one cue. | Interface |
| Connection types | Displays the connection type and part name on an editor event. | None |
| Adaptive score | A soft instrumental bed. Climb and fast descent bring a quicker pulse. Orbit and deep space open up the rhythm and raise the melody. Each body's index selects a harmonic variation. | Music |
| Wind | A filtered air sound that increases with dynamic pressure. It fades in vacuum and when KSP packs the vessel for standard warp. | Ambience |
| Engine rumble and exhaust | A low vibration follows measured engine thrust. Air density adds a brighter stereo roar. A powered craft in vacuum retains a muffled vibration. | Spacecraft |
| Chimes | Short tones for stages, liftoff, reaching orbit, arrival at a new body, fast atmospheric descent, touchdown and splashdown. They also follow the visual countdown on the [Flight panel](Flight.md). | Interface |
| Captions | Shows short event notices independently of all sound settings. Engine notices mark the start and end of thrust. Brief stage changes can share one notice. | None |
| Reflected light | Adds a soft light on the spacecraft from a nearby sunlit planet or moon. The panel shows the selected body and relative brightness. | None |

**Mix** scales the editor clicks and all four flight layers together. The two strips in flight show the latest left and right signal peaks for Farbound. The master and category volumes still apply, and stock sounds continue. You can use just wind and captions alongside them. If you cannot hear anything, check the KSP category sliders and Mix. Turning all four flight layers off and back on also retries opening the flight audio stream.

The Flight panel countdown is advisory. You control staging. Cue timing follows simulation time and the sound device's buffer, so it can trail the display or skip beats under warp. The fast-descent cue uses speed and vertical motion in an atmosphere. Use the Flight panel for heat and landing telemetry.

## Engines

To hear the difference between a firing engine and the air rushing past the craft, enable **Engine rumble and exhaust** and leave **Wind** off. Thrust is the sum of active, ignited engine modules on the current vessel. Fuel starvation, shutdown and thrust limiters affect the sound. The overlay uses the total thrust of the vessel, so shutting down one of two firing engines changes its level without triggering a cutoff notice.

Farbound samples thrust about 13 times per real second. The engine list refreshes after staging, vessel changes and periodically during flight. The engine layer fades out during packed time warp, including programmed burns, and on EVA. The effect is synthesized and makes no changes to stock sound clips or part configurations.

## Reflected light

Try a low orbit over the day side of Kerbin. Point the camera at a shaded surface facing the planet and toggle **Reflected light**. Near a moon, the parent planet can illuminate a ship even when local terrain is dark.

The effect chooses one bright reflector within 120 body radii, based on apparent size, albedo and the sunlit fraction visible from the vessel. A simple sightline check accounts for the host body blocking the view or a moon in its parent's shadow. Brightness is compressed for visibility. Tints are artistic approximations. The effect omits full eclipse geometry, atmospheric attenuation and differences in stellar luminosity.

One shadowless light follows the active craft in exterior flight view. It uses the root model's rendering layer and a 360 m range, so nearby parts on that layer can also catch the light. Large vessels, custom materials and low graphics settings may limit visibility. Map and internal views suppress it. Turning it off removes the light without changing stock lighting, materials or saves.

## Verification

Run `dotnet run --project tests/Ambience` from the project root to check assembly feedback, countdown edges, flight phases, pressure and thrust response, engine notices, light phases and occlusion, silence, stereo levels, distinct arrangements, continuity across different audio buffers and managed allocations during rendering. The original score and sound effects use oscillators and filtered noise. No recorded clips or external sound packs are needed.

In a live test save, enable both editor options. Attach a tank to a stack, fit a mirrored pair of fins and choose a new root. Compare the sounds and captions. Disable the editor options and repeat to check stock behavior.

Launch with all flight layers disabled and verify stock sound. Enable captions alone, then add chimes and run the countdown. Pause halfway, resume, cancel, restart and stage manually. Compare a throttled engine at sea level and in orbit. Cut thrust, confirm a single end notice and try restarting. Check that wind fades at the atmosphere boundary and the score varies on ascent, in orbit and near a different body.

Compare the reflection on opposite sides of Kerbin. Enter map and internal views and return to flight. Switch vessels, return to the space center and reload the flight. Watch for lingering lights and listen for extra streams, clicks or sound during pause. These checks require KSP and audio hardware.
