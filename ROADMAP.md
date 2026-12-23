# Junkyard Garage | Development roadmap

**Unity 2022.3 · Windows · December 22, 2026**  
[Workshop controls](West-Works.txt) · [Interactive roadmap](Roadmap.html)

Body Shop now includes panel selection, dent pulling, patch repair, filler, sanding and a spray booth. Customer diagnostics, estimates, road tests and receipts are available. Drivetrain work has started with transmission swaps. Next up is comparing quarter-mile results by setup.

## Recommended release order

The order is a suggestion. Each row describes an end-to-end test for a future release.

| Phase | Proposed work | Ready when a player can… |
|---|---|---|
| **01 · Finish bodywork** | First release available. Test panel repairs and paint across the fleet. Bumpers and fixed roofs now support repair and separate paint finishes. Open vehicles skip roof work. | Repair one door, save halfway, reload, finish the paint and see that same door change on the road. |
| **02 · Diagnose and get paid** | Available. Try the F7 instruments, save an estimate, road-test the repaired vehicle and check its receipt. | Diagnose an overheating car, replace the failed part, road-test it and see the job profit. |
| **03 · Build a drivetrain** | In progress. Gearbox swaps are available in My bays > Service. Next, save race results by gearbox and final drive, then add clutch capacity, suspension, boost and dyno tuning. | Swap a drivetrain and compare two saved quarter-mile runs with different gearing. |
| **04 · Recover a barn find** | Introduce an abandoned vehicle, a winch, lowboy ramps, tie-downs and vehicle auctions. | Find a wreck, recover it without a loading shortcut, rebuild it and sell it at auction. |
| **05 · Give the county consequences** | Add fuel stops, breakdowns, collision damage, changing grip, mud and a dirt circuit. | Run a wet dirt event, damage a vehicle, recover it and repair the damage at the shop. |
| **06 · Put West Works to work** | Add digging and dumping, grading, logging contracts, machine wear and haul weights. | Excavate a measured volume, load a truck, deliver it and receive the correct payout. |
| **07 · Grow the business** | Add staffed bays, delivery routes, rental properties, payroll and a profit ledger. | Assign two jobs to different employees and reconcile income, wages and supplies after a day. |

## Feature inventory

The middle column reflects current project code and controls. The right column describes proposed additions. Test coverage varies across the fleet.

### Workshop

| System | In the game | Ideas to add |
|---|---|---|
| **Drive-in service** | Drive into Bay 01 or purchased West Works, raise the door with O, park and press G. | Add a second working lift and a floor marking for trailer clearance. |
| **First-person tools** | Poly Molly Repair Garage benches, tool chests, tool board, parts shelf, tire rack and changer, compressor, extinguisher and oil drum in both bays. Run python BakeGarage.py with the folder of individual GLBs and Pillow installed. Three stocked workbenches, task lights, floor drains, tool belt, individual fasteners, ratchet strokes and saved jobs. | Add stripped threads, extractor sockets and a torque inspection report. |
| **Lifting equipment** | Trolley jack, four stands, wheel interlocks and a powered shop lift. | Detect incorrect jack points and show chassis support diagrams. |
| **Shop air** | M controls the compressor. Y switches threaded fasteners to the impact wrench in close-up. | Add hose reels and quick couplers that fit multiple air tools. |
| **Engine teardown** | Remove the hood where fitted. Use the mobile crane and rotating stand to reach pistons and crankshaft. | Add compression tests, bearing measurements and machining. |
| **Engine exchange** | Owned projects can exchange complete engines of the same vehicle category with P at a loaded stand. Faults follow the engine. | Replace the exchange menu with physical transfers between adjacent bays and check mount fit. |
| **Body repair** | B starts dent pulling or rust repair. Use N before starting to choose an installed door, hood, front fender, rear quarter, bumper or fixed roof. Grind, cut, clamp, weld, fill and sand on the car. | Add structural measurements, panel gaps and blending across adjacent panels. |
| **Fluid service** | I selects four fluids. Z drains and C fills in 10% increments. | Add physical drain plugs, catch pans, dipsticks, bleeding and spill cleanup. |

### Vehicles

| System | In the game | Ideas to add |
|---|---|---|
| **Fleet and interiors** | New angular body shells, inset lamps and planar glass for cars and trucks, including two locally imported sports cars. 71 vehicle profiles total. Four rebuilt machines have removable rear covers, cab doors and glass. Eight new motorcycle frames with removable saddles, tapered tanks, exhaust upgrades and separate wheel, body and engine meshes. Camera changes preserve wheel removal. Use Junkyard > Verify fleet teardown and customization in Unity to check every entry. | Prioritize unique silhouettes and model-specific dashboards. Track licensed assets per vehicle. |
| **Exterior finish** | Sport Coupe and Midnight Interceptor use local Toptopology shells with removable assemblies. Metallic paint flakes, shaped door handles, classic, utility and modern mirror housings, projector lamps, rear lights, brake rotor and exhaust details. | Add panel-specific grime and age-dependent fading. Check each model in sunlight and at night. |
| **Paint and trim** | Body kits, wheels and trim colors. F6 deploys the spray booth for individual panels. N selects a panel and R cycles colors before primer, base and clear. | Add masking tape, custom stencils, paint mixing, editable liveries and overspray correction. |
| **Performance** | Owned road cars and trucks can swap a street 5-speed, close-ratio 6-speed or overdrive 4-speed. Automatic shifts, gear and RPM display, free refits, engine and brake upgrades, and separate final-drive tuning for eligible cars. | Add saved comparisons, clutch capacity, editable gear ratios, adjustable suspension, alignment, turbo and supercharger kits, ECU tuning and dyno graphs. |
| **Vehicle access** | Doors, hood and glass can be taken off in service. | Add hinged doors, hood and trunk, winding windows, ignition, functional gauges and adjustable mirrors. |
| **Protection** | Roll cage fabrication and welding are available. | Use impacts to bend panels, damage cooling and suspension, and trigger mechanical breakdowns. |

### County

| System | In the game | Ideas to add |
|---|---|---|
| **County driving** | Roads with gravel shoulders and guideposts, textured ground, layered pines, Broken Vector park trees, timber fencing, river rocks, a mill village, an east-bank campsite, mountain peaks, a river, M map, moving clouds, day and night lighting and selectable rain. | Add seasonal weather, mud ruts, marked river crossings and off-road shortcuts. |
| **Salvage** | Buy junkyard vehicles and rebuild them for resale. | Add barn clues, auctions, salvage lots, fuel stations and working pump nozzles. |
| **Competition** | South Strip quarter-mile runs, personal bests, timed wheel changes, build challenges and a drive-in paddock with crew, display cars, machinery and wind-blown planting. | Add reaction times, tire temperature, a dirt circuit and seasonal leaderboards. |

### Heavy equipment

| System | In the game | Ideas to add |
|---|---|---|
| **West Works** | Purchase the separate yard for heavy equipment service. Haul machinery with a truck and trailer. Excavate land on both riverbanks, including paved ground, or dig the stockpile 28 m west of West Works. Lower the teeth below grade, curl and lift. Cuts change wheel contact and persist in saves. Tip soil into a cut to backfill. Bedrock is 3 m below grade. Lower with numpad 2, curl with 6, lift with 8 and tip with 4. For the JCB rear bucket use 5 to scoop, 9 and 3 to raise and extend, then 0 to tip. Load either 3 m³ dump truck. Exit the loader and press F by the cab. Drive with WASD, stop on solid ground and hold Page Up to unload. Page Down lowers the bed. F parks the truck. Truck positions, cargo and scoopable piles persist. Enter near a full truck in the yard still sells the load for $150. West Works displays the same excavator and skid steer used for driving. JCB backhoe front lift 8/2 and curl 6/4, rear boom 9/7, reach 3/1 and bucket 5/0 on the number pad. JCB geometry is included with creator attribution in StreamingAssets/JCB-Credits.txt. HD Iron Mule boom 8/2 and wheel lift 6/4 on the number pad. HD mini excavator boom 8/2, dipper 9/7, bucket 6/4 and blade 3/1 on the number pad. HD skid steer lift 8/2 and bucket 6/4 on the number pad. Run python BakeEquipment.py with the licensed HD GLB from the project root to enable each local model. | Drive onto lowboy ramps and secure loads with chains, ratchets and wheel chocks. |
| **Hauling** | Hitch and load controls plus daily heavy haul jobs with delivery payouts. | Add winches, recovery straps, overturned vehicles and roadside rescue contracts. |
| **Machine operation** | Heavy vehicles can be driven, serviced and transported. | Add excavator digging, bulldozer terrain deformation, logging, material weights and construction contracts. |

### Career

| System | In the game | Ideas to add |
|---|---|---|
| **Customers** | Customer symptoms and saved findings, simulated F7 compression, charging and cooling tests, estimates, optional road tests and the ten most recent itemized receipts. | Add intermittent faults, customer approval of revised quotes and warranty returns. |
| **Economy** | Rebuild parts, manage spares, repair and resell projects, expand covered bays and hire crew for bonuses. | Track parts, hours and net profit per job. Assign mechanics and delivery drivers. Rent or buy property. |

### Settings

| System | In the game | Ideas to add |
|---|---|---|
| **Player controls** | Hold right mouse to look around on foot or in the cab, or orbit a chase camera that recenters on release. Driving HUD with RPM, gear, compass and on-foot vehicle directions, Esc settings, saved Windowed, Fullscreen windowed and Exclusive fullscreen modes on F11, plus separate volume sliders. | Add remappable controls, gamepad prompts, accessibility options and wheel support. |

## 24 additional proposals

These ideas are optional. Each entry includes a way to test the finished feature.

| Area | Feature | What to build | Playtest |
|---|---|---|---|
| Workshop | **Magnetic parts trays** | Label hardware by assembly and carry trays between bays. | Reassemble a door using its original fasteners after a reload. |
| Workshop | **Glass replacement** | Cut adhesive, lift cracked glass and lay a fresh seal. | Run a water test and find a missed corner. |
| Workshop | **Paint matching** | Read a paint code and compare a test card in daylight. | Blend a replacement door into faded factory paint. |
| Workshop | **Frame straightening** | Measure diagonals and pull a bent chassis on a frame rack. | Restore alignment before the new panels fit. |
| Workshop | **Fabrication bench** | Measure, bend and notch tubing for custom bumpers. | Bolt a hand-built bumper onto two compatible models. |
| Workshop | **Detailing** | Pressure wash, clay, polish and vacuum auction vehicles. | Photograph before and after condition for a listing. |
| Vehicles | **Tire machine** | Break beads, mount tires and balance each wheel. | Eliminate a speed-dependent steering vibration. |
| Vehicles | **Electrical harnesses** | Trace wiring diagrams with a meter and replace damaged connectors. | Restore a dead brake light without replacing the bulb. |
| Vehicles | **Cooling pressure tests** | Pump up a cold cooling system and spot leaking hoses. | Confirm pressure holds after replacing a clamp. |
| Vehicles | **Alignment rack** | Measure toe and camber on turn plates. | Correct uneven tire wear and road pull. |
| Vehicles | **Custom exhaust** | Route pipes around the suspension and choose mufflers. | Compare sound and ground clearance on the same route. |
| Vehicles | **Build notebook** | Save tune sheets, receipts, paint codes and photos per vehicle. | Revert a track setup to its previous street settings. |
| County | **Parts delivery routes** | Choose between same-day pickup and scheduled shipping. | Collect an urgent order before a customer deadline. |
| County | **Swap meets** | Trade rare trim and discontinued components at weekend markets. | Finish a restoration using a part found at a meet. |
| County | **Inspection station** | Test brakes, lights, steering and emissions. | Pass a retest after addressing the failure report. |
| County | **Night navigation** | Use working roadside signs, map pins and trip distance. | Complete a delivery after dark without the full map. |
| Heavy equipment | **Forklift and pallets** | Unload crates, engines and tires from delivery trucks. | Stack labeled pallets and retrieve one for a job. |
| Heavy equipment | **Hydraulic service** | Diagnose worn seals, leaking lines and weak cylinders. | Restore bucket lift capacity after rebuilding a ram. |
| Heavy equipment | **Interchangeable attachments** | Fit buckets, forks and grapples to compatible quick couplers. | Complete two contract types with one loader. |
| Heavy equipment | **Mobile service truck** | Stock a truck with a compressor, tools and spares. | Repair a stranded excavator without hauling it home. |
| Career | **Warranty history** | Track prior work by vehicle and part serial number. | Identify whether a repeat fault qualifies for free service. |
| Career | **Specialist reputation** | Earn referrals for restorations, race builds or fleet work. | Unlock a specialist order by completing related jobs. |
| Career | **Parts supplier accounts** | Compare brands, lead times, core deposits and bulk discounts. | Return a used starter for credit on a replacement. |
| Career | **Fleet maintenance** | Schedule recurring inspections for local businesses. | Keep a fleet operating while rotating vehicles through service. |

## Before each release

- Load an existing career and start a fresh save. Check money, inventory and any unfinished work.
- Drive into the correct shop, complete the new task, save and reload, then drive back out.
- Test at least one car, one truck, one bike and one heavy machine where applicable.
- Record known limitations, update the controls and move verified additions into the current column.
- Push each tested feature separately and keep licensed assets out of the public source tree.
