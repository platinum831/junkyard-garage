# Junkyard Garage | Development roadmap

**Unity 2022.3 · Windows · December 22, 2026**  
[Workshop controls](West-Works.txt) · [Interactive roadmap](Roadmap.html)

Start with a complete bodywork job. Grinding, cutting and welding already work on the vehicle. Finishing the same panel with filler, sanding and paint gives the player a visible result to drive home.

## Recommended release order

The order is a suggestion. Each row describes an end-to-end test for a future release.

| Phase | Proposed work | Ready when a player can… |
|---|---|---|
| **01 · Finish bodywork** | Let players select any rusty panel, pull dents, sand filler and paint in a spray booth. | Repair one door, save halfway, reload, finish the paint and see that same door change on the road. |
| **02 · Diagnose and get paid** | Connect customer symptoms to pressure, electrical and compression tests. Add quotes and itemized bills. | Diagnose an overheating car, replace the failed part, road-test it and see the job profit. |
| **03 · Build a drivetrain** | Add mount compatibility, transmissions, clutch limits, suspension geometry, boost and a dyno. | Swap a drivetrain and compare two saved quarter-mile runs with different gearing. |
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
| **First-person tools** | Tool belt, hand tools, individual fasteners, ratchet strokes and saved jobs. | Add stripped threads, extractor sockets and a torque inspection report. |
| **Lifting equipment** | Trolley jack, four stands, wheel interlocks and a powered shop lift. | Detect incorrect jack points and show chassis support diagrams. |
| **Shop air** | M controls the compressor. Y switches threaded fasteners to the impact wrench in close-up. | Add hose reels and quick couplers that fit multiple air tools. |
| **Engine teardown** | Remove the hood where fitted. Use the mobile crane and rotating stand to reach pistons and crankshaft. | Add compression tests, bearing measurements and machining. |
| **Engine exchange** | Owned projects can exchange complete engines of the same vehicle category with P at a loaded stand. Faults follow the engine. | Replace the exchange menu with physical transfers between adjacent bays and check mount fit. |
| **Body repair** | B on a rusty project starts direct grinding, cutting, patch clamping and MIG welding on the left side. | Select individual damaged panels. Add dent pulling, filler and sanding. |
| **Fluid service** | I selects four fluids. Z drains and C fills in 10% increments. | Add physical drain plugs, catch pans, dipsticks, bleeding and spill cleanup. |

### Vehicles

| System | In the game | Ideas to add |
|---|---|---|
| **Fleet and interiors** | 71 vehicle catalog entries with procedural models, cabin details and individual body profiles. | Prioritize unique silhouettes and model-specific dashboards. Track licensed assets per vehicle. |
| **Exterior finish** | Revised paint reflections, projector lamps, rear lights, brake rotor and exhaust details. | Add panel-specific grime and age-dependent fading. Check each model in sunlight and at night. |
| **Paint and trim** | Base, roof, rim and graphic colors, body kits and selectable wheels. | Build a walk-in spray booth with masking, primer, color, clear coat and editable liveries. |
| **Performance** | Engine upgrade tiers, brake upgrades and short, standard or tall final drives. | Add gearbox swaps, clutch capacity, gear ratios, adjustable suspension, alignment, turbo and supercharger kits, ECU tuning and dyno graphs. |
| **Vehicle access** | Doors, hood and glass can be taken off in service. | Add hinged doors, hood and trunk, winding windows, ignition, functional gauges and adjustable mirrors. |
| **Protection** | Roll cage fabrication and welding are available. | Use impacts to bend panels, damage cooling and suspension, and trigger mechanical breakdowns. |

### County

| System | In the game | Ideas to add |
|---|---|---|
| **County driving** | Roads, a river, a map on M, a day and night cycle, and selectable rain. | Add seasonal weather, mud ruts, marked river crossings and off-road shortcuts. |
| **Salvage** | Buy junkyard vehicles and rebuild them for resale. | Add barn clues, auctions, salvage lots, fuel stations and working pump nozzles. |
| **Competition** | South Strip quarter-mile runs, personal bests, timed wheel changes and build challenges. | Add reaction times, tire temperature, a dirt circuit and seasonal leaderboards. |

### Heavy equipment

| System | In the game | Ideas to add |
|---|---|---|
| **West Works** | Purchase the separate yard for heavy equipment service. Haul machinery with a truck and trailer. | Drive onto lowboy ramps and secure loads with chains, ratchets and wheel chocks. |
| **Hauling** | Hitch and load controls plus daily heavy haul jobs with delivery payouts. | Add winches, recovery straps, overturned vehicles and roadside rescue contracts. |
| **Machine operation** | Heavy vehicles can be driven, serviced and transported. | Add excavator digging, bulldozer terrain deformation, logging, material weights and construction contracts. |

### Career

| System | In the game | Ideas to add |
|---|---|---|
| **Customers** | Repair requests, faults, inspections, deadlines and customer preferences. | Add intermittent faults, diagnostic tests, estimates, customer approval and warranty returns. |
| **Economy** | Rebuild parts, manage spares, repair and resell projects, expand covered bays and hire crew for bonuses. | Track parts, hours and net profit per job. Assign mechanics and delivery drivers. Rent or buy property. |

### Settings

| System | In the game | Ideas to add |
|---|---|---|
| **Player controls** | Escape settings, fullscreen and separate sound sliders. | Add remappable controls, gamepad prompts, accessibility options and wheel support. |

## Before each release

- Load an existing career and start a fresh save. Check money, inventory and any unfinished work.
- Drive into the correct shop, complete the new task, save and reload, then drive back out.
- Test at least one car, one truck, one bike and one heavy machine where applicable.
- Record known limitations, update the controls and move verified additions into the current column.
- Push each tested feature separately and keep licensed assets out of the public source tree.
