# Junkyard Garage · Roadmap 2

[Interactive edition](https://junkyard-garage-roadmap-831.spunkypiece8.chatgpt.site/#next) · [Original roadmap](ROADMAP.md)

Engine playtest · Fixed invalid resale prices on vehicles with no faults.

Stand controls · Select a bolt and drag or tap Left to remove and Right to install. Use Down on grips. Quick drags now count on release.

Engine playtest · The stand now disables duplicate bare block purchases and keeps your $460.

Engine playtest · Steam and smoke now clear while servicing the vehicle.

Engine playtest · Gasket replacement now restores the normal 82°C service temperature.

Engine playtest · HUD and stand agree below failure. Hands-on with staged teardown and heat damage, the compact reached 111% / 129% torque at 2,000 / 6,000 rpm, stalled on gasket failure and restarted after repair. Arrow strokes worked at 110 Nm. Windows career retest on Old Pickup: four hood bolts removed and installed at 45 Nm with 24 mouse strokes. Manual engine internals remain pending. Separate Unity Play Mode teardown and reassembly passed 818 bolt operations and 436 other tool operations across stock, rebuilt four-cylinder, crate V8, twin-turbo V8, pro race and stock motorcycle layouts.

Mouse ratchet · Track press, drag and release positions between frames. Test a fast stroke and ignore duplicate releases.

**Engine building and destruction · Playtest** · Pull the engine with the hoist and lower it onto the stand. Press T, then B for 12 component sets. Strip to the listed depth, buy matching parts and reverse with Q. At full teardown you can start a new bare block. Check bearing clearance, complete break-in and compare dyno pulls. Heat, lean mixtures, boost, high rpm, wear and heavy front impacts can destroy internals. Return a stalled vehicle to My bays and replace every broken set.

**Hands-on playthrough · Phases 1–2 in progress** · Bought a Panel Van on Easy and checked Limo tint in the preview. Paint swatches and labels now select the same finish and update the hex preview. Reload preserved the van and tint. Clicking Green changed the van and preview to #2B8A5A. The on-foot HUD now points to My bays when a vehicle is stored. Verified the Bay 01 label after loading. On-foot controls now describe free look and sit below the navigation card. Day 2 · Connected the MIG and compressor, charged to 125 PSI, connected air and opened the booth. Fixed the exhaust fan shutting down during panel changes. Reloaded hood pass 1 of 48. My bays now distinguishes unfinished paint, bodywork and fluid service from missing parts. Added a contrasting spray guide for shallow viewing angles. Test build uses assisted movement, camera turns and tool holds. Phase 2 · Measured 12.60 V unloaded and 14.20 V under load, reversed the probes and tried both OBD-II buttons. Added scan and clearing feedback. Phases 3–10 await hands-on checks.

**Automated playtest · 10/10** · One career ran through phases 1–10 in Unity Play Mode, including save and reload, driving and wear. Prepaid repairs now block duplicate charges. Fit or return outstanding parts before selling or crushing a vehicle. Expired jobs and returned rentals refund unused orders overnight.

**Phase 1 playtest** · After cutting out rust, hold left mouse on four amber marks. Use left/right arrows for width and up/down for height. Press T to choose 0.8, 1.0 or 1.2 mm steel. Match the opening, then hold left mouse on each edge to shear the patch. The first cut locks the settings. After four cuts, clamp and weld the formed patch. Thicker steel heats more slowly.

**Filler, sanding and primer** · After welding, hold left mouse over each amber target to spread filler. Connect air for 80-grit leveling and 180-grit finishing. Press F6 to prime the same panel. All 16 primer passes seal the repair, then apply base and clear coats. F5 saves the last completed target.

**Surface preparation** · On a rusty panel, connect shop air and press B. Finish dent pulls first. During the first 16 passes, T cycles the grinder, sand (70 PSI) and glass beads (45 PSI). Hold left mouse and sweep the amber targets. F5 saves your progress.

Expand indicates a working foundation with more planned. Playtest items are in the current build.

## 1. Bodywork and restoration

Strip a corroded door, fabricate a patch and finish it to match the neighboring panel.

- **Playtest** · Sandblasting and media blasting
- **Playtest** · Body filler, sanding and primer stages
- **Playtest** · Custom sheet metal fabrication
- **Playtest** · Cut out and replace rusted sections directly on the vehicle — After cutting, hold LMB on the center ring to lift out the rusted steel before measuring the patch.
- **Playtest** · Paint booth ventilation and curing — In F6, press Y to start the exhaust fan. Keep it on for 12 seconds after clear coat to cure the finish.
- **Playtest** · Window tinting — My bays → Paint → Glass tint offers Stock, Smoke, Carbon and Limo for owned vehicles with glass.
- **Playtest** · Custom roll cage tube bending — My bays → Weld → Bend shapes the main hoop. Adjust the radius from 80 to 180 mm before welding both joints.
- **Playtest** · Chassis and tube-frame fabrication — After an F8 pass, plug in the MIG. In My bays → Weld, trace two seams per stage for lower rails, crossmembers and X bracing.

## 2. Diagnostics and mechanics

Trace a fault, repair it to specification and verify the engine under load.

- **Playtest** · Functional multimeter and electrical testing — F7 → Multimeter. Select both probes and toggle the electrical load to compare voltages.
- **Playtest** · OBD-II scanner with fault codes — F7 → OBD-II. Read current faults and clear resolved codes after repairs.
- **Playtest** · Compression and leak-down testers — F7 → Leak-down. Connect shop air at 80 PSI or higher, pressurize individual cylinders and compare with Compression.
- **Playtest** · Individual engine bearing clearances — On the engine stand, gauge each rod and main cap during reassembly. Select shells for 30–50 microns of clearance.
- **Playtest** · Torque specifications and bolt tightening sequences — Follow the numbered bolt order. Set the torque dial to the displayed game target. Press Y to switch from impact to hand tightening for the final 20%.
- **Playtest** · Stripped bolts and broken bolt extraction — Overtightening in close-up can strip or snap bolts. Use Y to choose drill or extractor and hold LMB over the marked fastener.
- **Playtest** · Fluid leaks that leave puddles — Oil and coolant leaks leave separate puddles. Repair the fault, then press I to absorb spills and C to refill the selected reservoir.
- **Playtest** · Engine break-in procedures — After engine repair or crankshaft refitting, idle for five seconds and complete two drive-and-coast cycles below 4000 rpm to restore full torque.

## 3. Performance and customization

Phase 3 hands-on testing - Old Pickup baseline 306 Nm and 204 hp. With +2% fuel at 6000 rpm, the second pull measured 307 Nm and 208 hp. Turbo ordered at Dock 1. 63 mm dual exhaust ordered at Dock 2. Installation pending. Tested camber, caster and toe adjustments. Lab now shows dyno readiness and installed components.

Measure a baseline, tune the drivetrain and compare repeat runs on a dyno.

- **Playtest** · Engine dyno with horsepower and torque graphs — My bays → Lab → Run pull. Compare torque and horsepower against the grey baseline bars, then use Set baseline to keep a run.
- **Playtest** · Turbocharger and supercharger installation — Lab → Induction. Fit a turbo for high-rpm boost or a supercharger for low-end torque. Swap back to stored kits for free.
- **Playtest** · ECU tuning and fuel mapping — Lab → ECU. Adjust fuel trim at 1200, 3500 and 6000 rpm. The engine blends these settings between points.
- **Playtest** · Custom exhaust fabrication — Lab → Exhaust. Choose 50, 63 or 76 mm pipe and rear, dual or side outlets. Build the assembly and compare the flow on the dyno.
- **Playtest** · Adjustable camber, caster and toe — Lab → Front alignment. Adjust camber, caster and toe per wheel. Use Stock to reset each setting.
- **Playtest** · Differential swaps and locking differentials — Lab → Rear differential. Choose open, limited slip or a selectable locker. Press K at 10 km/h or slower to switch the locker.
- **Playtest** · Engine overheating and cooling upgrades — Watch coolant temperature while driving. Above 108°C, ease off to restore power. Fit twin fans and an alloy radiator in the Lab.
- **Playtest** · Functional nitrous systems — Install or refill an eight-second bottle in the Lab. Hold N at full throttle between 1800 and 6100 rpm once moving. Overheating and break-in disable injection.
- **Playtest** · Custom suspension and lift kits — Lab → Suspension. Fit street, trail or long-travel kits and trim front and rear height independently by up to 20 mm. Adjust springs and damping in Service.

## 4. Recovery and salvage

Find a wreck, recover it safely and decide whether to rebuild or scrap it.

- **Playtest** · Abandoned vehicles hidden throughout the map — Search off road, including northwest of the garage. Walk within 3.6 m and press E to recover a wreck. Hold M for the count.
- **Playtest** · Barn finds with unknown mechanical conditions — Look for red barns northwest and southeast. Recover the vehicle with E and inspect it in My bays to reveal its faults.
- **Playtest** · Police impound auctions — B → Junkyard. Bid against the salvage dealer on one police impound vehicle each day. Only a winning bid costs money.
- **Playtest** · Flood-damaged and fire-damaged vehicles — My bays → Isolate. Flush flood-contaminated oil or replace burnt wiring, then refill the drained reservoir with I and C in service.
- **Playtest** · Functional rollback tow trucks — Iron Mule, Tow Truck or Flatbed. Stop with a wreck behind you and press U. Drive back to Bay 01 and press U to unload for $250.
- **Playtest** · Chains, recovery straps and snatch blocks — Walk to the Trail Jeep’s front hook and press U before grabbing it. Reverse to tension chains or straps. Hold H to reel cable or the double line.
- **Playtest** · Vehicle crushing and scrap recycling — My bays → Service → Inspect scrap. Preview weight and payout, lower the press three times, then confirm or cancel. Installed engines yield a rebuildable core.
- **Playtest** · Salvage titles and roadworthiness inspections — My bays → Service → Inspect. Repair mechanical faults, refill fluids and pass F7 and F8 to obtain a rebuilt title. Uncertified vehicles sell at a discount.

## 5. World and weather

Drive the same route in different seasons and handle a roadside emergency.

- **Playtest** · Four seasons with accumulating snow — B → Town → Next season. Start winter snowfall and check depth on M. Seasons change every seven business days.
- **Playtest** · Frozen lakes and breakable ice — Look for the lakes north and south of town on M. Winter ice darkens under load, breaks into water and refreezes overnight.
- **Playtest** · Flooding and rising river levels — Rain and thaw raise Mill River. Hold M to check flood depth and affected roads. Water slows vehicles and reduces grip.
- **Playtest** · Dynamic potholes and road deterioration — Wet weather, flooding and winter accelerate wear at twelve road sites. Watch for deep potholes marked red on M.
- **Playtest** · Fuel stations with manually operated pumps — Park within 7 m of a Fuel marker. Exit, press E at the pump, walk back to the car and hold LMB. E stows the nozzle. An empty car has an emergency 2 L refill.
- **Playtest** · AI traffic and roadside breakdowns — Find the flashing pickup on M. Walk up and hold E for three seconds to earn $125. Traffic slows in rain and snow and yields to obstacles.
- **Playtest** · Off-road trails and rock crawling — Follow the Rock trail marker on M. Start at the green posts and drive through all six gates in order. The first finish each day pays $180.
- **Playtest** · Car meets, drag racing and demolition derbies — My bays → Race. Enter the paddock meet, run a 201 m sprint or ram a rival in a 70-second derby. R forfeits a race.
- **Playtest** · Wildlife and pedestrians — Watch traffic yield at the striped north and south crossings. Approach deer east or west of town on foot or by car to see them flee.

## 6. Heavy equipment

Rent machinery, haul it to a job and complete a construction contract.

- **Playtest** · Bulldozers, wheel loaders and motor graders — Buy a chassis variant at West Works in the business menu. Dispatch from My bays. Lower the dozer or grader blade with 2 and drive forward, or load trucks with the larger wheel loader bucket.
- **Playtest** · Equipment rental dealership — Rent at West Works for $250 until midnight. Return early from My bays. Rental upgrades are not refunded.
- **Playtest** · Gravel, sand, asphalt and concrete materials — Order 3 m3 of gravel, sand, asphalt or concrete for an empty site truck from Business. F at the cab, Page Up to dump. Recovered loose piles count as mixed soil.
- **Playtest** · Road construction contracts — Build the signed access road south of the pit at (-178, -18). Tip 3 m3 gravel then 3 m3 asphalt within 6 m for $1100 daily.
- **Playtest** · Foundation excavation — Use M to find the foundation north of West Works. Dig 25 to 85 cm around each orange stake. Backfill deeper cuts. All nine pads pay $950 once.
- **Playtest** · Hydraulic hose failures and repairs — Hydraulic controls wear the hose over five minutes of use. Park and replace it for $85 in Business before or after a loss of pressure.
- **Playtest** · Equipment transport permits — Buy a $75 day permit under Business before loading machinery with L. Renew after midnight to deliver. Cars and scrap are exempt.
- **Playtest** · Forestry and logging equipment — Take the harvester to the marked pine at (-116,74). Lower the grapple, tap 6 to cut, lift with 8 and carry west to (-134,74). Lower and tap 4 to collect $650 daily.
- **Playtest** · Working cranes and forklifts — Pick up a beam at (-116,52) or pallet at (-116,36). Lower with 2, tap 6, lift with 8 and carry west to the orange pad at x=-134. Lower and tap 4 for $800 or $500.
- **Playtest** · Snowplowing contracts — In winter with at least 3 cm of snow, lower the snowplow with 2 and drive the centre of the west road from (-210,2) to (-174,2). Clear 12 sections for $750 and improved traction.

## 7. Business and land ownership

Buy a parcel, source every building component and open a staffed second shop.

- **Playtest** · Purchase residential, commercial and industrial land — B / Business / Land office. Buy any of three 24 m square parcels along the north road. M marks owned sites with a star.
- **Playtest** · Design buildings using a blueprint editor — Manage your parcel and click cells to add or remove 5 x 6 m bays. Residential, commercial and industrial plots allow 3, 6 and 9 bays respectively. Cyan lines mark the footprint.
- **Playtest** · Install foundations, framing, roofing and siding by hand — Buy the individual slab, frame, roof and siding kits for each planned bay. Walk to each orange installation post and press E. The first slab locks the blueprint.
- **Playtest** · Run electrical wiring, plumbing and compressed air lines — After siding, purchase wiring, water pipe and air line kits. Press E at the supply post and again at the opposite socket for each run. Wiring powers the ceiling light.
- **Playtest** · Hardware and building supply stores — Use M to find Builders Supply (-64,11) and County Hardware (72,11). Press E at a counter and select your parcel. Store orders save $15 per kit.
- **Playtest** · Material pickups and scheduled deliveries — Counter purchases travel in your inventory. Walk to the owned parcel sign and press E to unload. Orders placed away from stores arrive at midnight.
- **Playtest** · Business loans and financing — Land office financing offers $2000 or $5000 with a 10 percent flat fee over 10 mornings. Shortfalls carry forward and early payoff is available.
- **Playtest** · Utility bills and property taxes — Review daily parcel tax and service charges in Land office. Power costs $6, water $4 and compressed air $5 per connected bay each morning. Unpaid amounts carry over.
- **Playtest** · Employees with individual skills — Hire a specialist for $150 per staffed site. Park matching work, own the right tools and keep bills current. Each morning repair costs $40. Skill grows every three repairs up to level three.
- **Playtest** · Multiple business locations — Open each staffed shop for $400. E at the north-side desk manages that location. Spare staff serve walk-ins after project repairs. Check each branch income and unpaid bills in Land office.

## 8. Physical inventory and logistics

Track an order from the supplier to a garage shelf and finally onto a vehicle.

- **Playtest** · Receive every purchased part as a physical item — My bays / Service offers physical orders for replaceable faults. Each paid order receives a numbered package at Parts Dock (-47,-13). Existing instant service remains available. Engine swaps, body kits, performance parts and bike and cosmetic upgrades ship through the dock. Owned refits are free. Return to the original upgrade row after receiving the part.
- **Playtest** · Open shipping boxes and unpack parts — Stand beside a numbered box on foot and press E to unpack it. Sealed parts cannot be fitted.
- **Playtest** · Carry small components by hand — Press E again to pick up an unpacked small part. Walk to the yellow receiving marker (-19,-13), press E to set it down and fit it in My bays / Service.
- **Playtest** · Move engines using hoists — For engine orders, press E after unpacking to attach the rolling delivery hoist. Walk it to receiving and press E to lower the engine.
- **Playtest** · Transport pallets using forklifts — Lower forklift tines beside a delivery, tap numpad 6 to secure it, then 8 to lift. At receiving use 2 to lower and tap 4 to unload. Unpack sealed cargo with E.
- **Playtest** · Organize shelves, cabinets and storage containers — South of receiving at z=-22, use E to store a carried part on the shelf, in the cabinet or container. Each holds four items. Look down to select a lower slot.
- **Playtest** · Secure cargo with ratchet straps — Carry a part or roll a hoist to an active tow-capable truck. Press E at the bed to load, E twice to tighten both straps and Left Shift + E to unload.
- **Playtest** · Lose unsecured cargo while driving — Hard braking, cornering and speed can dislodge an unsecured order. Two straps prevent loss. Find dropped cargo on M and recover it with E.
- **Playtest** · Order incorrect parts and return them — Select a model before ordering. Wrong fitment blocks installation. At the dock, hold Left Shift and press E on the box or carry an opened item back to the dock sign for a full refund.
- **Playtest** · Maintain a computerized inventory system — Use B / Tools / Inventory computer or E at the terminal (-22,-11). Search orders, inspect fitment, see shelf locations, mark a package on M and check rebuilt stock.

## 9. Player life and progression

Start in a rental, earn certifications and separate personal spending from the business.

- **Playtest** · Buy and furnish a house — B / Town / Personal life lets you buy the Pine Lane house at (-74,46). Add a bed, sofa, dining table and lamp. Press E twice at your bed to rest.
- **Playtest** · Rent an apartment when starting — Choose the apartment or garage on the new career screen. The first rental day is free, then $35 per morning. Cancel in Personal life. Buying a house ends the lease.
- **Playtest** · Purchase personal vehicles — Cycle road models in the Personal showroom. Buy a ready-to-drive vehicle and dispatch it from My bays. Personal sales start at 75 percent and give no business points.
- **Playtest** · Working cellphone with calls, messages and GPS — P opens the phone while playing without loaded trailer cargo. Call dispatch or request a 5 L fuel delivery. Pick a destination for a compass bearing, distance and map marker.
- **Playtest** · Online vehicle marketplace — Phone / Auto Exchange refreshes three listings daily. Compare reported faults and prices. Accept buyer offers for parked, repaired personal vehicles with no outstanding orders.
- **Playtest** · Mechanic training and certifications — Enroll at Technical college in Personal life for $120. Finish three matching repairs yourself for 15 percent off that specialty. Employee repairs do not count.
- **Playtest** · Character clothing and protective equipment — Choose a jacket in the wardrobe. Paid colors cost $45 each. Buy the $95 visor and toggle it to reduce the flash and glare during welding.
- **Playtest** · Optional hunger, fatigue and sleep — Enable hunger and fatigue in Personal life. Eat for $8 and rest in a bed or end the day. Walking and running slow above 65 percent hunger or fatigue. Disabled by default.
- **Playtest** · Personal and business bank accounts — P / Banking moves money between business and personal balances. Personal starts at zero. Fund rent before midnight. Personal car sales credit only your personal account.

## 10. Advanced vehicle simulation

Check that damage, wear and repairs stay consistent across a save and reload.

- **Playtest** · Soft-body vehicle deformation — Body mesh vertices flex toward a permanent dent after an impact. Park and straighten the shell in My bays / Service. Collision detection still uses the rigid chassis.
- **Playtest** · Realistic crash damage — Impact speed and chassis impulse determine damage. Front and rear hits reduce drive power. Side impacts pull steering and weaken front braking. Repair mechanical damage separately from dents in Service.
- **Playtest** · Physical engine and transmission mounts — Two engine bushings and one transmission mount react to drivetrain torque. Hard impacts soften individual mounts. Park and replace damaged mounts for $65 each in Service.
- **Playtest** · Individual wiring and hydraulic connections — Park and use Service to isolate ignition, pump relay, headlights or brake line. Heavy machines also require lift supply and bucket return. Check disconnected leads after hard hits.
- **Playtest** · Dynamic tire deformation — Watch the tire contact patch flatten and the sidewalls bulge under wheel load, then recover as the suspension unloads. WheelCollider still handles road contact.
- **Playtest** · Persistent mechanical wear — Drive to accumulate odometer distance, bearing wear, brake pad wear, clutch wear and tire wear. Service shows saved percentages and individual replacement prices.
- **Playtest** · Metal fatigue and weld failures — Rough driving and impacts fatigue metal and welds. Reinforce before failure. A failed weld removes the last cage or tube section. Use the existing welding tools to restore it.
- **Playtest** · Vehicle weight distribution — Fuel, cages, upgrades, bucket loads, rollback cargo and dump loads change rigidbody mass and balance. Check active vehicle weight and front/rear percentages in Service after driving.
- **Playtest** · Physical suspension component failures — Corner strikes can blow dampers, bend control arms and collapse springs. Severe wheel loads also damage dampers. Repair each affected corner in Service to restore suspension response.
- **Playtest** · Fully simulated fuel delivery systems — Watch rail pressure on the HUD. Low fuel in hard turns, pump wear, clogged filters, injector wear and crash leaks restrict delivery. Inspect flow and replace affected parts in Service.

## Recommended build order

1. Physical parts inventory
2. Hardware and automotive supply stores
3. Parts pickup and delivery
4. Land purchasing
5. Custom shop blueprint editor
6. Physical building construction
7. Engine dyno and tuning
8. Functional rollback tow trucks
9. Barn finds and salvage auctions
10. Employee management

## Start from nothing · Planned career mode

Begin with limited cash, no vehicle, tools or garage. Work for other businesses, buy your first tools, rebuild a wreck and earn enough to open your own shop.

## Starting work from the roadmap

Open **Junkyard Garage Roadmap** on the Windows desktop or run `python Tools/roadmap_runner.py` with Python 3.10+ and a signed-in Codex CLI. The launcher opens Roadmap 2 in your browser. Expand a phase, pick **Start task** or **Test & fix**, review the request, then choose **Start in Codex**.

Each confirmed request uses your Codex account and runs as a separate local task in this Unity checkout. It can edit the game, run tests and push tested changes to GitHub. Keep the computer awake. Check **Read task result** before starting more work. A finished run can still report a blocker. Reload the page after changes to see the new roadmap.

The launcher accepts requests only on this PC. It stops after one hour without a connected page or running task. Open the phase to see live progress or click Show phase. The latest report is kept locally in Logs/roadmap-result.json. The static HTML and phone views provide **Get request** for copying the same intent into Codex.
