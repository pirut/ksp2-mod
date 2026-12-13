# Farbound audio and captions

Open **Farbound → Audio** to choose what you hear. All layers and captions start off. Your choices last until you quit KSP. The editor and flight options operate independently.

| Control | What changes | KSP volume setting |
| --- | --- | --- |
| Connection sounds | Distinct short clicks for stack and surface attachments, a root change and detaching a part in the VAB or SPH. Rapid symmetry events can share one cue. | Interface |
| Connection types | Displays the connection type and part name on an editor event. | None |
| Adaptive score | A soft instrumental bed. Climb and fast descent bring a quicker pulse. Orbit and deep space open up the rhythm and raise the melody. Each body's index selects a harmonic variation. | Music |
| Wind | A filtered air sound that increases with dynamic pressure. It fades in vacuum and when KSP packs the vessel for standard warp. | Ambience |
| Chimes | Short tones for stages, liftoff, reaching orbit, arrival at a new body, fast atmospheric descent, touchdown and splashdown. They also follow the visual countdown on the [Flight panel](Flight.md). | Interface |
| Captions | Shows short event notices independently of all sound settings. Recent cues can suppress overlapping notices. | None |

**Mix** scales the editor clicks and all three flight layers together. The two strips in flight show the latest left and right signal peaks for Farbound. The master and category volumes still apply, and the stock soundtrack continues. You can use just wind and captions alongside it. If you cannot hear anything, check the KSP category sliders and Mix. Turning all three flight layers off and back on also retries opening the flight audio stream.

The Flight panel countdown is advisory. You control staging. Cue timing follows simulation time and the sound device's buffer, so it can trail the display or skip beats under warp. The fast-descent cue uses speed and vertical motion in an atmosphere. Use the Flight panel for heat and landing telemetry.

## Verification

Run `dotnet run --project tests/Ambience` from the project root to check assembly feedback, countdown edges, phase changes, pressure response, silence, stereo levels, distinct arrangements, output continuity across different buffer sizes, one-shot cue lengths and managed allocations during rendering. The original score and sound effects are synthesized from oscillators and filtered noise. No recorded clips or external sound packs are needed.

In a live test save, enable both editor options. Attach a tank to a stack, fit a mirrored pair of fins and choose a new root. Compare the sounds and captions. Disable the editor options and repeat to check stock behavior.

Launch with all flight layers disabled and verify stock sound. Enable captions alone, then add chimes and run the countdown. Pause halfway, resume, cancel, restart and stage manually. Try music in ascent, orbit and near a different body. Verify that wind fades at the atmosphere boundary. Switch vessels, return to the space center and reload the flight. Listen for extra streams, clicks or sound during pause. These playback checks require KSP and audio hardware.
