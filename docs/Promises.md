# What the KSP 2 team announced

The central idea was a campaign where each trip makes the next one possible. A player could land a starter base, prove a mining run, let deliveries continue while flying other missions, and use the fuel and materials to build an interstellar ship in orbit. The first major update delivered exploration and science. The later parts of that loop remained public plans in the releases reviewed here. [Pillars], [Routes], [Science], [April], [History]

**Scope** • Reviewed 13 December 2026. This ledger covers public feature claims from the August 2019 reveal through the June 2024 v0.2.2.0 notes, the latest developer patch identified in the official Steam announcement history. The store still describes Early Access and warns that plans may be out of date. Community projects, datamined material, hypothetical questions and trailer scenery alone do not establish an official commitment. Deleted posts, private plans, every livestream comment and individual bug fixes are outside the evidence set. [Reveal], [Store], [History], [June]

**How to read the tables** • Status refers to **KSP 2**. The IDs let a separate KSP 1 implementation report its coverage without implying that a proposal, demonstration or partial feature has shipped. The short source links lead to the underlying records. Dates and source types are listed [below](#sources).

| Status | Evidence |
| --- | --- |
| Released | A launch description, release notes or player documentation identifies the behavior in an available build. Quality and reliability vary. |
| Announced | The publisher, store or developer explicitly identified a future feature. The reviewed releases do not establish that it shipped. |
| Design | A developer described an intended mechanic, scope or technical direction. Details could change. |
| Preview | An example, prototype, early proposal, estimate or aspiration. No fixed final specification follows from it. |
| Revised | A later statement changed the original plan or scope. |
| Boundary | The team excluded the feature, left it open, or set a limit on the claim. |

## Building and launching

| ID | Status | Public feature | Evidence |
| --- | --- | --- | --- |
| BUILD-01 | Released | Sandbox construction of rockets, aircraft, rovers and other craft. The launch catalog advertised over 350 new or revised parts, including pods, tanks, cargo, engines and wheels. | [Launch], [EA] |
| BUILD-02 | Released | One Vehicle Assembly Building (VAB) switches between vertical and horizontal work for rockets, planes and rovers. | [Guide] |
| BUILD-03 | Released | Edit multiple independent assemblies side by side. Save all of them as one workspace with its own filename and a separate vehicle name. | [Guide], [Demo] |
| BUILD-04 | Released | Choose which assembly to launch, change its root or anchor, and attach repeated assemblies with symmetry. | [Guide], [Demo] |
| BUILD-05 | Released | Six orthographic views support precise alignment. Camera controls move along the craft or focus on a part. | [Store], [Guide] |
| BUILD-06 | Released | Part sorting, size groupings and categories help locate compatible components. The team described sorting by type as the default. | [Store], [Demo], [Design] |
| BUILD-07 | Released | Procedural wings, stabilizers and control surfaces replace much of the need to tile fixed wing sections. | [Launch], [Guide], [Updates] |
| BUILD-08 | Released | Paint an individual part or an entire craft. Use a flag and name to give the agency an identity. | [Guide], [Launch], [Agencies] |
| BUILD-09 | Released | Flexible engine mounting, including surface attachment, supports custom clusters. A larger part size category entered the catalog. | [Parts], [Launch] |
| BUILD-10 | Released | A trip planner estimates the velocity change needed for a destination. The team documented errors for some routes. | [Demo], [Guide] |
| BUILD-11 | Released | Stage-by-stage thrust-to-weight ratio, burn duration and delta-v for a selected environment and altitude. Readouts update in flight. | [Science], [April] |
| BUILD-12 | Released | The space center has multiple launch choices. Player documentation lists four pads, two runways and a boat launch at one center. | [Base], [Science] |
| BUILD-13 | Design | Show the difference between surface and stack attachment, mark the anchor, preview connections and confirm a successful joint with visual and audio feedback. | [UX] |
| BUILD-14 | Preview | Early editor ideas included suggesting parts that fit the current selection and more detailed live diagnostics of balance and forces. | [Demo], [Nate] |

## Flight, navigation and physics

| ID | Status | Public feature | Evidence |
| --- | --- | --- | --- |
| FLY-01 | Released | Fly throughout the original planetary system with vehicle physics, orbital mechanics and recognizable orbital locations. | [Reveal], [EA], [Interview] |
| FLY-02 | Released | A redesigned flight display groups navigation, stage and time controls. The map shows trajectories, intersections and encounters. | [EA], [Updates] |
| FLY-03 | Released | Visualize atmospheric limits, spheres of influence and the points where a flight crosses into or out of a body's gravitational region. | [Store], [Guide] |
| FLY-04 | Released | Plan a finite burn. The trajectory shows the segment under thrust, including acceleration over time. | [Store], [Guide] |
| FLY-05 | Released | Use more time-warp settings and keep accelerating during long burns outside an atmosphere. Some controls remain unavailable in warp. | [EA], [Guide], [June] |
| FLY-06 | Released | Pause time while inspecting or operating vehicle systems. Later updates signal warp and explain blocked actions. | [Launch], [June] |
| FLY-07 | Released | A skippable launch countdown, attitude hold and selectable stability-assist directions. The countdown was shortened in June 2024. | [Guide], [June] |
| FLY-08 | Released | Chase camera aligns with the controlling part. A capture camera adds adjustable speed, dolly, pan and roll for filming. | [Guide] |
| FLY-09 | Released | A consolidated Part Manager gives access to hard-to-click parts. A separate Resource Manager tracks fuel by part. | [Design], [Updates] |
| FLY-10 | Released | Re-entry heating affects individual parts. Heat shields, exposure, thermal tolerances and atmospheric effects matter. | [Science], [Notes], [Updates] |
| FLY-11 | Released | Revised joints reduce flex on larger craft. The designers still expected slender stacks to flex. | [Science], [Nate] |
| FLY-12 | Released | Buoyancy for surface craft and a dedicated dock with launch infrastructure for marine missions. | [Notes], [Science] |
| FLY-13 | Released | Revised parachute safety and drag, breakage alerts, extra flight autosaves, direct recovery from the flight display and maneuver planning even with zero indicated delta-v. | [June] |
| FLY-14 | Released | A player-accessible cheats menu and a flight report after crashes. | [Notes], [Updates] |
| FLY-15 | Design | Internal cockpit views were planned. The team described preparing cockpit geometry for them. | [Nate] |
| FLY-16 | Design | Tree and rock collisions were slated for optimization. Launch notes described space center buildings as collidable and initially indestructible. | [Guide] |

## Learning and accessibility

| ID | Status | Public feature | Evidence |
| --- | --- | --- | --- |
| LEARN-01 | Released | The Training Center pairs animated explanations with hands-on practice flights, spanning basic rocketry through interplanetary maneuvers. | [Guide], [Updates] |
| LEARN-02 | Released | Pause a real mission to practice a tutorial and return to the active flight afterward. | [Guide] |
| LEARN-03 | Released | Cadet orientation prompts, a starter vehicle, and additional lessons. For Science! added two tutorials. | [Notes] |
| LEARN-04 | Design | The team planned to extend instruction alongside milestones. Examples included precision landing, docking, aircraft and troubleshooting. | [Design], [Nate] |
| LEARN-05 | Design | Teach orbital mechanics without removing the engineering challenge. Explain failure states and help players understand the next step, including the difference between returning to the editor and reverting flight progress. | [Reveal], [EA], [April] |
| LEARN-06 | Preview | The UI team tracked font contrast and scaling, audio-only countdowns, crowded map labels, fine maneuver control and mission requirements in the editor as areas for improvement. | [Updates] |

## Science and exploration

| ID | Status | Public feature | Evidence |
| --- | --- | --- | --- |
| SCI-01 | Revised | The March 2023 FAQ described Science and resource-based Exploration separately. In October the team chose one evolving Exploration campaign, intended to carry progress forward through later milestones. | [FAQ], [Campaign] |
| SCI-02 | Released | Exploration offers a progression campaign alongside Sandbox. Collect science through experiments and missions to unlock parts. | [Store], [Science] |
| SCI-03 | Released | Research and Development opens a four-tier technology tree with future nodes and part families available to preview. | [Campaign], [Notes] |
| SCI-04 | Released | Mission Control offers increasingly difficult authored objectives. The first milestone shipped 11 primary missions and 30 secondary missions. | [Notes], [Campaign] |
| SCI-05 | Released | Track active objectives and completed missions in flight. Later patches added waypoint guidance and landing requirements for early missions. | [Science], [Updates], [June] |
| SCI-06 | Released | Nine new science parts with meaningful shape and mass requirements. Collect observations on land, in air, at sea and in space. | [Notes], [Store], [Science] |
| SCI-07 | Released | An experiment control indicates when new observations or samples are available at the present location. Inspect results and reward conditions in a research inventory. | [Science], [Campaign] |
| SCI-08 | Released | Transmit data in communications range or recover it with the vehicle. Physical samples need recovery on the home world. | [Science], [Field] |
| SCI-09 | Released | Crew can gather science on excursions outside a vessel, with dedicated animations. Different regions and flight situations yield different results. | [Science], [Field] |
| SCI-10 | Released | Geological formations, anomalies and special research locations reward travel. More distant exploration offers larger returns. | [Science], [Updates] |
| SCI-11 | Design | Make missions voluntary, provide reasons to go beyond the launch complex, and avoid a campaign-ending cash shortfall. | [Nate], [Demo], [FAQ] |
| SCI-12 | Announced | Add more missions, hidden discoveries and locations as the game expands. | [Updates], [Store] |
| SCI-13 | Design | Asteroids and telescopes were identified as future additions with artwork prepared. No delivery date was given. | [Nate] |

## Colonies and off-world construction

| ID | Status | Public feature | Evidence |
| --- | --- | --- | --- |
| COL-01 | Announced | Establish custom surface colonies on other bodies, including extraction sites and low-gravity launch complexes. | [EA], [Launch], [Pillars] |
| COL-02 | Announced | Establish orbital and deep-space settlements that can serve as stations and logistics hubs. | [Launch], [Routes], [Year] |
| COL-03 | Design | Carry starter modules on an actual flight, deliver them to the selected site, and deploy an inflatable founding module. | [Pillars], [Nate] |
| COL-04 | Design | A Base Assembly Editor builds and rearranges connected structures, spanning small trusses and large habitats. The vehicle and colony editors share controls. | [UX], [Nate], [April] |
| COL-05 | Announced | Structural design has physical consequences. A tall or unsupported structure can fall. The team also described moving and crashing orbital colonies. | [Store], [Routes], [Nate] |
| COL-06 | Announced | Combine power, living space and vehicle assembly facilities. Expand infrastructure to enable additional functions. | [EA], [Store] |
| COL-07 | Preview | An early design linked discoveries and new technology to population growth events at colonies with nursery facilities. Details of the final population system were unsettled. | [Demo], [Parts] |
| COL-08 | Design | Begin with delivered supplies and limited services. Grow local production and refueling capacity toward self-sufficiency with little routine supervision. | [Pillars], [Design] |
| COL-09 | Announced | Construct and launch vehicles from established colonies. Choose launchpad locations, build local mining rovers and support new expeditions. | [EA], [Routes], [Nate] |
| COL-10 | Announced | Build enormous interstellar craft in orbital drydocks where assembly and launch avoid surface constraints. | [Pillars], [Routes], [Nate] |
| COL-11 | Preview | A rotating orbital test colony was shown. Ring sizes and functions were discussed. Simulation of varying artificial gravity was outside that design. | [Year], [Parts] |
| COL-12 | Preview | Part studies included roads, runways, orbital launch clamps, deep scanners, wind turbines and geothermal generators. | [Models], [Archive] |
| COL-13 | Design | No fixed colony size ceiling was planned. Practical scale would depend on hardware. The team expected more parts than the trailers displayed. | [Nate] |

## Resources, production and supply routes

| ID | Status | Public feature | Evidence |
| --- | --- | --- | --- |
| RES-01 | Announced | Locate and extract deposits on distant worlds. Geography, scarcity and distance to existing infrastructure affect where to establish a site. | [Launch], [Design] |
| RES-02 | Design | Process raw material through production chains into usable resources. The designers discussed roughly 14–15 resources, with overlap across worlds. | [Design] |
| RES-03 | Announced | Use materials to build structures and vehicles, produce special fuels and unlock new capabilities. Availability would replace money as the limiting factor in the mature campaign. | [Store], [FAQ], [Routes] |
| RES-04 | Design | Fly or drive a successful resource-gathering run once, then repeat it automatically. The example was a rover drilling and returning to its base. | [Routes] |
| RES-05 | Announced | Automate resource deliveries between colonies, using orbital hubs to link distant sites and potentially different systems. | [Campaign], [Routes] |
| RES-06 | Design | Account for the duration of a proven route and debit and credit its participants in the background. More detailed launch-window logic was a possible later iteration. | [Nate] |
| RES-07 | Design | Model resource production and consumption outside the active physics area. Use vessel connectivity, priorities and requests to distribute supplies. | [Flow], [Heat] |
| RES-08 | Preview | The team showed factory designs for methane and oxygen propellant, monopropellant, xenon, helium-3 and metallic hydrogen. | [Factories] |
| RES-09 | Design | Make some advanced capabilities depend on off-world sourcing. Keep earlier propulsion useful in locations with abundant common resources. | [Design], [Parts] |
| RES-10 | Preview | Harvesting atmospheric resources was discussed. The final list of sources, recipes and collection equipment was unspecified. | [Design] |

## Propulsion, electricity and heat

| ID | Status | Public feature | Evidence |
| --- | --- | --- | --- |
| TECH-01 | Released | New propulsion choices include liquid hydrogen, hydrogen tanks and nuclear thermal engines. The designers differentiated roles such as booster, sustainer and orbital engine. | [Launch], [Parts], [Engines] |
| TECH-02 | Announced | Unlock additional fuels, larger structures and engines powerful enough to move interstellar ships. | [Launch], [Store] |
| TECH-03 | Design | Fusion-powered megaships, including an inertial-confinement fusion concept. The team also described very high-thrust, high-efficiency drives. | [EA], [Interview] |
| TECH-04 | Preview | The team identified a nuclear pulse propulsion concept in reveal material and later mentioned very large interstellar engines. | [Interview], [Nate] |
| TECH-05 | Design | Metallic hydrogen engines with a different operating envelope and resource needs. The team also previewed an additional electric propulsion option. | [Parts] |
| TECH-06 | Preview | Colony power concepts progressed from compact fission to two kinds of fusion reactors. | [Power] |
| TECH-07 | Design | Manage heat from production facilities, power generators and engines. Exhaust can expose nearby structures to heat. Environmental conditions, including shade, atmosphere and water, affect cooling. | [Heat] |
| TECH-08 | Design | Add scalable radiators, thermal planning tools and background calculations for long-duration missions and colonies. The wider thermal design went beyond the released re-entry model. | [Heat], [Nate], [Archive] |
| TECH-09 | Preview | The team showed a dual-mode nuclear engine and discussed additional radiator designs. Reaction to prototypes could change the release plan. | [Archive], [Design] |

## Interstellar flight and destinations

| ID | Status | Public feature | Evidence |
| --- | --- | --- | --- |
| STAR-01 | Announced | Visit multiple star systems. The creative director cited a three-system commitment leading to 1.0. Debdeb was the first named destination beyond the home system. The statement does not specify three *additional* systems. | [Worlds], [Nate], [Routes] |
| STAR-02 | Announced | Navigate an interstellar journey with a large ship, using fuel, propulsion and infrastructure made available through exploration. | [Launch], [Store] |
| STAR-03 | Design | Start from a departure orbit, plot and execute long burns, turn around and decelerate for arrival. A midpoint reversal was an example profile. Long journeys use time warp. | [Parts], [Interview] |
| STAR-04 | Design | Plot an intercept with a moving target star. Preserve local precision at very large distances so craft can operate around remote bodies. | [Nate], [Engineering] |
| STAR-05 | Announced | Arrive with functioning craft, deploy landers and rovers, and discover new challenges, resources and secrets on other worlds. | [Launch], [Store], [FAQ] |
| STAR-06 | Announced | Charr illustrated a hot iron world near its star. Ovin illustrated a ringed super-Earth with demanding gravity. | [Store], [Nate], [Discussion] |
| STAR-07 | Announced | Rask and Rusk illustrated a close binary planet pair. | [Reveal], [Store] |
| STAR-08 | Design | The binary case would apply gravity from both planets to a spacecraft, changing approach and landing conditions with orbital phase. An unstable equilibrium point was conditional. | [Engineering] |
| STAR-09 | Preview | Gurdamma was described as a primordial Earth analogue. Dev video discussions and a community index also identify Donk, Glumo, Merbel, Puf and Skut. These names are leads about intended variety, with no final orbit or system assignment inferred. | [Art], [Worlds], [Discussion], [Index] |
| STAR-10 | Design | Axial tilt was part of the planet technology. The original system was intended to retain familiar masses and orbital positions. | [Interview], [Nate] |

## Multiplayer

| ID | Status | Public feature | Evidence |
| --- | --- | --- | --- |
| MP-01 | Announced | Friends can cooperate on exploration and contribute to the same agency's space program. | [Launch], [Race] |
| MP-02 | Announced | Different agencies compete to reach milestones or align with one another. Agencies operate from separate sites on the home world. | [Race], [Agencies] |
| MP-03 | Design | The creative director described four separate agency space centers. This is distinct from the four pads at the initial space center. | [Nate], [Base] |
| MP-04 | Design | Players can be present at the same time for races and physical encounters, including vehicle collisions. | [Launch], [Nate] |
| MP-05 | Design | Visit another player's colony, dock there and trade resources. | [Engineering] |
| MP-06 | Design | Drop in and out over time, building resources and sharing routes between settlements asynchronously. | [Nate] |
| MP-07 | Design | Independent timelines with reconciliation when players interact was the tentative answer to time warp. The specific synchronization rules were left open. | [Nate] |

## Worlds, visuals, sound and character presentation

| ID | Status | Public feature | Evidence |
| --- | --- | --- | --- |
| AV-01 | Released | Reworked surfaces across the original system, with varied terrain and landmarks visible from orbit through landing. | [Launch], [EA] |
| AV-02 | Released | Clouds and atmospheric scattering, subsequently revised for For Science! | [Store] |
| AV-03 | Design | Reflected light from nearby worlds and moons was intended to add illumination at night. | [Interview] |
| AV-04 | Released | Atmospheric entry effects respond to heating. Later patches adjusted when they appear. | [Notes], [Updates] |
| AV-05 | Preview | The team explored plasma colors for different atmospheres, more informative airflow effects, multilayer clouds and a new exhaust treatment. | [Art], [Nate], [April] |
| AV-06 | Released | More varied crew appearances, including new hair and accessories, plus EVA science animations. | [Notes], [Updates], [Science] |
| AV-07 | Released | Engine sounds informed by recordings of actual rocket launches. | [Recording], [Launch] |
| AV-08 | Released | Workshop construction sounds, environmental ambience, flight wind and sound effects sensitive to the presence of an atmosphere. | [Store], [Science] |
| AV-09 | Released | Original music recorded with live musicians changes with flight conditions. | [Store], [Launch] |
| AV-10 | Released | The launch announcement reported Logitech G peripheral lighting tied to flight states. | [Launch] |

## Mod support and technical scope

| ID | Status | Public feature | Evidence |
| --- | --- | --- | --- |
| MOD-01 | Released | Community mods existed in Early Access. The team highlighted community additions, including an orbital survey tool. | [Updates], [Nate] |
| MOD-02 | Announced | The team promised broader access to game systems and further developer support for mod authors. Existing community work alone cannot establish delivery of that tooling. | [Reveal], [Launch] |
| MOD-03 | Design | Colony systems were intended to allow alternative designs by modders. Iterative tooling releases and guidance for part creators were discussed. | [Pillars], [Parts] |
| MOD-04 | Announced | The UI team said it would share its internal style guide with modders when further tools rolled out. | [Updates] |
| MOD-05 | Boundary | The 2019 FAQ explicitly excluded direct compatibility with KSP 1 saves and mods in the sequel. | [Reveal] |
| MOD-06 | Design | Improve physics performance and stability as ship size, vessel count and the number of parts per save grow. No guaranteed frame rate or universal part budget was given. | [Reveal], [FAQ], [Parts] |
| MOD-07 | Preview | Engineers discussed physics level of detail, interstellar positioning, graphics improvements and lower terrain memory use. Individual implementation strategies remained subject to change. | [Interview], [Engineering], [April] |

## Platforms, input and commercial commitments

| ID | Status | Public feature | Evidence |
| --- | --- | --- | --- |
| REL-01 | Revised | The 2019 reveal targeted a 2020 PC release followed by PS4 and Xbox One. The revised plan started with PC Early Access in February 2023 and dropped those console generations. | [Reveal], [EA], [FAQ] |
| REL-02 | Released | Windows PC Early Access launched 24 February 2023 on Steam, Epic Games Store, the publisher's store and other digital channels. | [Launch], [Store] |
| REL-03 | Announced | PlayStation 5 and Xbox Series X and S were planned after the PC Early Access period. | [EA], [FAQ] |
| REL-04 | Design | The March FAQ put macOS and Linux on an extended roadmap without dates. Steam Deck optimization remained under consideration. | [FAQ] |
| REL-05 | Released | Single-player offline play. Steam lists interface and subtitle support for 12 languages, with English full audio. | [Store], [FAQ] |
| REL-06 | Announced | Flight stick and throttle support was promised without a date. | [Nate] |
| REL-07 | Revised | The initial suggested price was US$59.99. PC Early Access launched at US$49.99 with a later price increase expected. | [Reveal], [Launch], [Store] |
| REL-08 | Announced | Roadmap features were to be included in the purchase. The FAQ ruled out microtransactions, paid in-game currency and loot boxes. | [FAQ] |
| REL-09 | Released | Feedback, bug reporting, developer communications and incremental quality-of-life and performance patches during Early Access. | [Store], [History], [Updates] |
| REL-10 | Announced | The team intended to reach 1.0 with the roadmap features, more parts, systems, anomalies, visual work and performance improvements. No fixed end date was specified in the Early Access FAQ. | [Store], [FAQ] |

## Claims to keep out of a completion checklist

| ID | Status | What the evidence supports | Evidence |
| --- | --- | --- | --- |
| LIMIT-01 | Boundary | No general full-system n-body simulation. The close binary was a special case. | [Engineering] |
| LIMIT-02 | Boundary | Faster-than-light flight was ruled out. The team did not confirm a relativistic time-dilation model. | [Nate], [Design] |
| LIMIT-03 | Boundary | Full life-support management was declined. An early discussion of shortages affecting productivity does not establish mandatory food, habitation heating or crew-rotation rules. | [Demo], [Nate], [Parts] |
| LIMIT-04 | Boundary | Visible ships physically flying every automated run were explicitly aspirational. Scheduled accounting came first. | [Nate] |
| LIMIT-05 | Boundary | Weather, seasons, wildlife, caves, fully procedural tanks and solar panels were discussed or deferred without firm scope. | [Nate], [Design] |
| LIMIT-06 | Boundary | Robotics and headset VR were possible post-1.0 discussions. An in-game training simulation does not establish headset support. | [Nate], [Guide] |
| LIMIT-07 | Boundary | The cited multiplayer statements establish no fixed player limit, hosting protocol, split-screen support, shared cockpit control or persistent public MMO. | [Race], [Nate], [Engineering] |
| LIMIT-08 | Boundary | No commitment to returning every KSP 1 part, expansion or career mechanic. The team emphasized changing redundant parts and replacing financial constraints. | [Guide], [FAQ] |
| LIMIT-09 | Boundary | First-person EVA, specific submarine equipment, a wind tunnel, solar sails, a standalone soundtrack and unlimited additional star systems were ideas or open questions. | [Nate], [Design], [Parts], [FAQ] |
| LIMIT-10 | Boundary | The promise of easier onboarding and years of play is a product goal. It supplies no measurable learning guarantee, service duration or strict delivery date. | [Store], [Launch] |

## Sources

The first group contains announcements, developer posts, Q&A records and release notes. The second contains interviews and demonstrations. The last provides secondary context about previews or released behavior. Dates marked ¹ indicate the review date for a live page. Q&A summaries can be condensed, and published specifications do not establish in-game reliability.

### Studio and publisher records

| Link | Date | Record |
| --- | --- | --- |
| [Reveal] | 2019-08-19 | Announcement and original FAQ |
| [Pillars] | 2020-04-16 | Developer Insights 3, colony design principles |
| [Engineering] | 2020-06-12 | Developer Insights 4, physics and networking |
| [UX] | 2020-11-27 | Developer Insights 7, interaction and editor design |
| [Power] | 2021-02-05 | Show and Tell, colony electricity |
| [Factories] | 2021-02-19 | Show and Tell, colony fuel factories |
| [Models] | 2021-06-11 | Show and Tell, part concepts |
| [Worlds] | 2021-10-29 | Official episode 4, Celestial Architecting |
| [Flow] | 2022-02-25 | Developer Insights 13, resource distribution |
| [EA] | 2022-10-21 | Private Division and Intercept, PC Early Access announcement |
| [Engines] | 2022-12-15 | Developer Insights 17, engine roles |
| [Recording] | 2023-01-11 | Official episode 7, Recording Rockets |
| [Guide] | 2023-02-17 | Pre-release notes and instructions for the initial build |
| [Launch] | 2023-02-24 | Private Division and Intercept, launch announcement |
| [FAQ] | 2023-03-02 | Intercept Games, Early Access FAQ |
| [Nate] | 2023-03-24 | Nate Simpson, Discord Q&A notes, condensed by the community team |
| [Design] | 2023-04-20 | Shana Markham, design director Q&A |
| [Art] | 2023-06-30 | Kristina Ness, art director Q&A |
| [Heat] | 2023-07-21 | Developer Insights 21, heat management |
| [Parts] | 2023-08 | Chris Adderley, mechanical design Q&A and transcript |
| [Campaign] | 2023-10-21 | Intercept Games, introduction to For Science! and updated campaign plan |
| [Science] | 2023-12-19 | For Science! launch announcement, second entry in the dated Steam feed |
| [Notes] | 2023-12-19 | For Science! v0.2.0.0 release notes |
| [Updates] | 2024-01 to 2024-06 | Developer posts, including the January 5 campaign review, January 22 UI discussion and January 30 v0.2.1.0 notes |
| [Year] | 2024-02-23 | Creative director's first anniversary update |
| [April] | 2024-04-25 | Creative director's update on the colony editor, performance and visuals |
| [June] | 2024-06-11 | Intercept Games, v0.2.2.0 release notes |
| [Store] | 2026-12-13¹ | Steam store, developer's Early Access description, feature list and platform details |
| [History] | 2026-12-13¹ | Steam, official announcement history |

### Press interviews

| Link | Date | Record |
| --- | --- | --- |
| [Interview] | 2019-08-23 | VGC interview with Nate Simpson |
| [Demo] | 2020-07-01 | PC Gamer interviews and development demonstration |
| [Routes] | 2022-11-17 | PC Gamer interview with Nate Simpson about colonies and progression |
| [Race] | 2022-11-17 | PC Gamer interview with Nate Simpson about cooperative and competitive play |
| [Agencies] | 2023-02-19 | GameSpot interview with Nate Simpson about agencies |

### Community records

| Link | Date | Record |
| --- | --- | --- |
| [Index] | 2021-02 onward | Community knowledge index, supplementary planet descriptions |
| [Discussion] | 2021-10-29 | Episode 4 discussion, including a developer comment and community planet list |
| [Archive] | 2024-04 onward | Community colony archive, especially the part studies and interview links |
| [Base] | 2026-12-13¹ | Community wiki, space center facilities |
| [Field] | 2026-12-13¹ | Community wiki, science rewards, transmission and sample recovery |

[Reveal]: https://forum.kerbalspaceprogram.com/topic/187315-kerbal-space-program-2-master-post/
[Pillars]: https://forum.kerbalspaceprogram.com/topic/200604-developer-insights-3-%E2%80%93-ksp2-design-pillars/
[Engineering]: https://forum.kerbalspaceprogram.com/topic/200602-developer-insights-4-%E2%80%93-ksp2-engineering/
[UX]: https://forum.kerbalspaceprogram.com/topic/200599-developer-insights-7-%E2%80%93-ksp-2-ux-architects/
[Power]: https://forum.kerbalspaceprogram.com/topic/200104-show-and-tell-new-power-generation-modules-for-colonies/
[Factories]: https://forum.kerbalspaceprogram.com/topic/200486-show-and-tell-colony-fuel-factories/
[Models]: https://forum.kerbalspaceprogram.com/topic/202990-show-and-tell-creating-new-parts/
[Worlds]: https://www.youtube.com/watch?v=wnQP5dhxlKU
[Flow]: https://forum.kerbalspaceprogram.com/topic/207046-developer-insights-13-%E2%80%93-ksp2-resource-system/
[EA]: https://ir.take2games.com/node/29196/pdf#page=1
[Engines]: https://forum.kerbalspaceprogram.com/topic/211060-developer-insights-17-engines-archetypes/
[Recording]: https://www.youtube.com/watch?v=ITaA59VJ0hE
[Guide]: https://forum.kerbalspaceprogram.com/topic/212081-kerbal-space-program-2-pre-release-notes/
[Launch]: https://taketwointeractivesoftwareinc.gcs-web.com/news-releases/news-release-details/kerbal-space-program-2-launches-early-access-today/
[FAQ]: https://forum.kerbalspaceprogram.com/topic/214234-ksp2-faqs/
[Nate]: https://forum.kerbalspaceprogram.com/topic/215852-324-discord-ama-answers/
[Design]: https://forum.kerbalspaceprogram.com/topic/216746-discord-ama-2-design-director-shana-markham-answers
[Art]: https://forum.kerbalspaceprogram.com/topic/218096-ama-3-art-director-kristina-ness-answers/
[Heat]: https://forum.kerbalspaceprogram.com/topic/218512-developer-insights-21-rockets-red-glare/
[Parts]: https://forum.kerbalspaceprogram.com/topic/218921-ksp2-ama-series-chris-nertea-adderley-answerstranscript/
[Campaign]: https://forum.kerbalspaceprogram.com/topic/220137-introducing-for-science-major-content-update-out-in-december/
[Science]: https://store.steampowered.com/news/posts/?enddate=1703009255&feed=steam_community_announcements
[Notes]: https://forum.kerbalspaceprogram.com/topic/221279-ksp2-release-notes-for-science-milestone-v0200/
[Updates]: https://steamcommunity.com/app/954850/allnews/
[Year]: https://forum.kerbalspaceprogram.com/topic/223815-one-year-of-ksp2/
[April]: https://forum.kerbalspaceprogram.com/topic/224590-some-improvements-on-the-way/
[June]: https://forum.kerbalspaceprogram.com/topic/225089-ksp2-release-notes-update-v0220
[Store]: https://store.steampowered.com/app/954850/Kerbal_Space_Program_2/
[History]: https://store.steampowered.com/oldnews/?appgroupname=Kerbal+Space+Program+2&appids=954850&feed=steam_community_announcements&headlines=1
[Interview]: https://www.videogameschronicle.com/features/interviews/an-in-depth-conversation-with-the-creator-of-ksp2/
[Demo]: https://www.pcgamer.com/space-odyssey-our-first-big-look-at-kerbal-space-program-2/
[Routes]: https://www.pcgamer.com/kerbal-space-program-director-explains-why-colonies-are-going-to-change-everything-lays-out-early-access-plans/
[Race]: https://www.pcgamer.com/kerbal-space-program-2-is-going-to-let-you-have-competitive-multiplayer-space-races/
[Agencies]: https://www.gamespot.com/articles/kerbal-space-program-2s-multiplayer-will-let-you-have-full-on-space-races/1100-6511655/
[Index]: https://forum.kerbalspaceprogram.com/topic/199981-kerbal-space-program-2-knowledge-repository/
[Discussion]: https://forum.kerbalspaceprogram.com/topic/205419-kerbal-space-program-2-episode-4-celestial-architecting/
[Archive]: https://forum.kerbalspaceprogram.com/topic/224423-the-comprehensive-colony-communications-archive
[Base]: https://kerbal.wiki/Kerbal_Space_Center
[Field]: https://kerbal.wiki/Science
