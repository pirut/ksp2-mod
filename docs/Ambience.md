# Farbound Studio

Open **Farbound → Studio** to choose sounds, captions, exterior effects, camera moves and device lighting. All effects start off. Sound and visual choices last until you quit KSP. The camera and hardware controls require a separate start each time.

| Page | Use it to |
| --- | --- |
| [Sound](#sound) | Hear flight cues, enable text captions or add editor feedback. |
| [Effects](#effects) | Light the ship from a nearby body, see airflow and follow engine plumes. |
| [Camera](#camera) | Frame a shot, record poses, play back a path and capture local PNGs. |
| [Devices](#devices) | Preview a color for the current flight phase or send it to supported Logitech devices on Windows. |

## Sound

| Control | What changes | KSP volume setting |
| --- | --- | --- |
| Connection sounds | Distinct short clicks for stack and surface attachments, a root change and detaching a part in the VAB or SPH. Rapid symmetry events can share one cue. | Interface |
| Connection types | Displays the connection type and part name on an editor event. | None |
| Adaptive score | A soft instrumental bed. Climb and fast descent bring a quicker pulse. Orbit and deep space open up the rhythm and raise the melody. Each body's index selects a harmonic variation. | Music |
| Wind | A filtered air sound that increases with dynamic pressure. It fades in vacuum and when KSP packs the vessel for standard warp. | Ambience |
| Engine rumble and exhaust | A low vibration follows measured engine thrust. Air density adds a brighter stereo roar. A powered craft in vacuum retains a muffled vibration. | Spacecraft |
| Chimes | Short tones for stages, liftoff, reaching orbit, arrival at a new body, fast atmospheric descent, touchdown and splashdown. They also follow the visual countdown on the [Flight panel](Flight.md). | Interface |
| Captions | Shows short event notices independently of all sound settings. Engine notices mark the start and end of thrust. Brief stage changes can share one notice. | None |

**Mix** scales the editor clicks and all four flight layers together. The two strips in flight show the latest left and right signal peaks for Farbound. The master and category volumes still apply, and stock sounds continue. You can use just wind and captions alongside them. If you cannot hear anything, check the KSP category sliders and Mix. Turning all four flight layers off and back on also retries opening the flight audio stream.

The Flight panel countdown is advisory. You control staging. Cue timing follows simulation time and the sound device's buffer, so it can trail the display or skip beats under warp. The fast-descent cue uses speed and vertical motion in an atmosphere. Use the Flight panel for heat and landing telemetry.

### Engines

To hear the difference between a firing engine and the air rushing past the craft, enable **Engine rumble and exhaust** and leave **Wind** off. Thrust is the sum of active, ignited engine modules on the current vessel. Fuel starvation, shutdown and thrust limiters affect the sound. The overlay uses the total thrust of the vessel, so shutting down one of two firing engines changes its level without triggering a cutoff notice.

Farbound samples thrust about 13 times per real second. The engine list refreshes after staging, vessel changes and periodically during flight. The engine layer fades out during packed time warp, including programmed burns, and on EVA. The effect is synthesized and makes no changes to stock sound clips or part configurations.

## Effects

### Airflow, atmospheric entry and engine plumes

Select **Airflow trails and atmospheric entry glow** in exterior flight. Twelve streamlines trail away from the measured surface velocity. Speed and dynamic pressure control their extent. At high speed a curved band forms on the upstream side of the vessel. The tint changes with the body. Duna and Orisca use violet, Eve green, Jool and Pelago pink, Laythe and Nerine blue, and other atmospheres amber. The shape estimates size from the ship's overall dimensions. The colors are artistic. Use the **Flight** page to check actual temperatures.

Select **Exhaust plumes at firing nozzles** to add a soft, tapered plume to up to twelve active thrust transforms. Plumes widen in vacuum and respond to the average thrust per nozzle on each engine. Angled visual nozzles on specially configured parts can differ from their physical thrust axes. Slide **Opacity** down to preserve subtle stock or third-party effects.

Both effects share one transient mesh on the active vessel's rendering layer. The panel displays the number of plumes and relative glow intensity. Packed time warp, EVA, map view and internal cameras suppress the mesh. Neither effect changes aerodynamics, heating, engine operation or recorded craft files.

### Reflected light

Try a low orbit over the day side of Kerbin. Point the camera at a shaded surface facing the planet and toggle **Reflected light**. The panel shows the source and its relative brightness. Near a moon, the parent planet can illuminate a ship even when local terrain is dark.

The effect chooses one bright reflector within 120 body radii, based on apparent size, albedo and the sunlit fraction visible from the vessel. A simple sightline check accounts for the host body blocking the view or a moon in its parent's shadow. Brightness is compressed for visibility. Tints are artistic approximations. The effect omits full eclipse geometry, atmospheric attenuation and differences in stellar luminosity.

One shadowless light follows the active craft in exterior flight view. It uses the root model's rendering layer and a 360 m range, so nearby parts on that layer can also catch the light. Large vessels, custom materials and low graphics settings may limit visibility. Map and internal views suppress it. Turning it off removes the light without changing stock lighting, materials or saves.

## Camera

Try a pass in a stable orbit at normal speed. Flight continues during filming. Keep control of the ship and leave space around it.

1. **Start free camera** keeps your opening angle as the craft turns. **Start chase camera** follows the active control point's heading. Both cameras move with the vessel's center. Their offsets are limited to 1.5 km.
2. Hold the travel buttons to move sideways, rise, drop or dolly. Hold the turn buttons to pan, tilt or roll. The sliders set speed, turn rate and field of view. **Face vessel** points the camera back toward the subject.
3. Choose **Mark pose**. Move the camera and mark a second pose. You can record up to eight. **Undo mark** removes the most recent pose. For a quick start, **Build arc pass** creates a five-pose pass on an empty path.
4. Set seconds per move and select **Play path**. Each move eases in and out. Press **F2** during the three-second lead-in to hide KSP's interface. Press F2 again to bring it back. Playback alone writes no files.
5. Select **Return to stock camera** to release the view and clear the path. Esc also ends it and may open KSP's pause screen. Pausing, switching vessels, changing to map or internal view, packing the vessel, changing scenes and losing application focus stop the camera.

Paths record camera offsets, angles and zoom in memory. Playback follows the current live ship. It does not rewind the vessel or record its flight. Positions interpolate in straight segments, so check for paths through scenery, terrain or the vehicle. While filming, stock camera controls, right-click part controls and point targeting are temporarily locked to avoid acting through a different view. Stock camera poses and field of view are restored after each render pass. Camera replacements and nonstandard rendering pipelines require separate compatibility tests.

### Local frame capture

**Take one PNG** schedules one still. **Play + 12 PNGs** samples twelve evenly spaced positions on the marked path. The game screen, including any visible panels, captions or chat, is captured after a three-second lead-in. Use F2 if you want a clean frame. Files go into a new **Screenshots/Farbound** subfolder in your KSP installation. Names are unique and existing frames stay intact. **Stop take** cancels the remaining frames while keeping the marks and already written images.

Capture is limited to 16,777,216 pixels per still. High-resolution sequences can occupy hundreds of megabytes. PNG encoding can slow individual frames, and the game keeps running between them. This produces a short still sequence without sound. For continuous video, run a screen recorder and choose **Play path**.

## Devices

The preview gives the phase name, an RGB swatch and the three percentage values on any platform. Optional hardware control uses the [Logitech G LED Illumination SDK](https://www.logitechg.com/en-us/programs/developer-alliance) on **64-bit Windows**. No SDK binary comes with the mod. Install [G HUB](https://www.logitechg.com/en-us/software/ghub) normally, enable game lighting integrations in it, and connect a compatible device. Starting an SDK session can interrupt running animations. Prefer one lighting application at a time.

1. In exterior flight open **Studio → Devices**. Check the phase and choose a brightness between 5% and 60%. The default is 30%.
2. Select **Enable for this flight view**. This affects **all supported lights** available to the SDK. Farbound waits a second for connection, requests a lighting snapshot and sends a color only after a successful snapshot. It sends at most one change per second, with no flashing or pulse effects.
3. Compare amber at the pad, orange on ascent, teal in orbit and violet in deep space. The screen labels work without hardware. A successful SDK response confirms submission. Check the physical result on each device.
4. Choose **Restore device lighting** when finished. Pausing, losing focus, opening map or internal view, changing vessels and exiting the scene also request restoration and shut down the session. Re-enable explicitly to start again. If the SDK disconnects, the game crashes or restoration fails, check the active profile in G HUB.

The adapter checks these [standard installation locations](https://gist.github.com/MKuranowski/2b8da4a33e58ced1a592e7345a36abd0) in order. Nonstandard or unsupported installations can use the preview.

- `%ProgramFiles%\LGHUB\sdks\sdk_legacy_led_x64.dll`
- `%ProgramFiles%\Logitech Gaming Software\SDK\LED\x64\LogitechLed.dll`

The adapter loads the local SDK through [Windows' restricted library search](https://learn.microsoft.com/en-us/windows/win32/api/libloaderapi/nf-libloaderapi-loadlibraryexw). It requires initialization, save, set, restore and shutdown support. It does not install drivers, change stored profiles, read arbitrary DLL paths or contact a network service. G HUB is a separate application.

## Verification

Run `dotnet run --project tests/Ambience` from the project root to check assembly feedback, countdown edges, flight phases, pressure and thrust response, engine notices, light phases and occlusion, silence, stereo levels, distinct arrangements, continuity across different audio buffers and managed allocations during rendering. The original score and sound effects use oscillators and filtered noise. No recorded clips or external sound packs are needed.

The suite also checks plume scaling, entry thresholds, camera bounds and interpolation, capture timing and cancellation. A simulated LED driver exercises snapshot failure, duplicate suppression, disconnection and restoration. The tests never activate a physical device.

In a live test save, enable both editor options. Attach a tank to a stack, fit a mirrored pair of fins and choose a new root. Compare the sounds and captions. Disable the editor options and repeat to check stock behavior.

Launch with all flight layers disabled and verify stock sound. Enable captions alone, then add chimes and run the countdown. Pause halfway, resume, cancel, restart and stage manually. Compare a throttled engine at sea level and in orbit. Cut thrust, confirm a single end notice and try restarting. Check that wind fades at the atmosphere boundary and the score varies on ascent, in orbit and near a different body.

Compare the reflection on opposite sides of Kerbin. Enter map and internal views and return to flight. Switch vessels, return to the space center and reload the flight. Watch for lingering lights and listen for extra streams, clicks or sound during pause. These checks require KSP and audio hardware.

For the visual checks, compare one firing engine at sea level and in vacuum, then check streamlines during a fast atmospheric descent. Verify the overlay disappears on shutdown or when turned off. Play a camera arc in low orbit, cancel during the lead-in, then repeat with one still and a twelve-frame sequence. Check framing against the distant planet and sky, field of view after exit, camera controls, part selection, cancellation on window focus loss and independent PNG filenames. With a compatible device, check restoration from a manually selected color on pause, deactivation and scene changes.
