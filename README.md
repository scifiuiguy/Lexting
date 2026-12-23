# Lexting: Type Words, Not Letters
## Rapid Spatial Gesture Text Input for XR

[![OpenXR](https://img.shields.io/badge/OpenXR-00897B.svg)](https://www.khronos.org/openxr/)
[![Unity](https://img.shields.io/badge/Unity-6000.0.60f1-black.svg)](Lexting_Unity/ProjectSettings/ProjectVersion.txt)
[![Version](https://img.shields.io/badge/version-0.7.0-blue.svg)](docs/implementation_plan.md)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

![Lexting matrix palm control — dual-hand typing volumes](images/header.png)

<a href="https://www.youtube.com/watch?v=iEIYjrBU6Sk"><img src="images/youtube-icon.webp" alt="YouTube" width="50" style="vertical-align: middle;"> Beginner Tutorial Here</a>

**Lexting** is an **OpenXR** spatial text-entry interface controlled with either hand or both hands. 

To type at **speeds that rival physical QWERTY** in mid-air with no tabletop, you **grab**, **drag**, and **turn your wrists** in a group gesture that maps to a dynamically conjugated, punctuated English word in under 0.5 seconds, yielding theoretical average limits above 120WPM for power users.

<hr style="border: 1px solid gray;">

<a id="introduction"></a>
<details>
<summary><b>🧊 Introduction</b></summary>
<hr style="border: 1px solid gray;">

<blockquote>
<details>
<summary><b>🌐 What is Lexting?</b></summary>
<hr style="border: 1px solid gray;">

Lexting is a rapid volumetric isotropic **hands-first XR text entry** system with no physical keyboard or furniture necessary. It is designed for competitive-speed text entry in spatial computing that works universally for users while sitting, standing, or even walking. It is especially needed as a replacement for ridiculously slow floating QWERTY UIs in XR since it is the only alternative that needs no tabletop, yet it can rival physical QWERTY throughput. Instead of typing keys one at a time on a flat QWERTY layout, you:

1. **Hover** into **nodes** inside each hand’s typing **volume** using an isotropic **hand cursor** so the real hand does not have to intersect and occlude the 3D widget.
2. **Grab** to type a letter or grab-hold to activate a whole word.
3. **Drag** across **nodes** to assemble up to **four letters** across both hands in one rapid dual-hand gesture.
4. **Filter** against an English dictionary in real time. Other languages will be supported in the future.
5. Release one hold of two to begin Finalization. **Finalize** the root word in the left hand volume, **conjugate** with dual-hand wrist orientations, and **punctuate** from the right-hand **volume**.
6. **Emit** text to subscribed `InputField` / `Text` components, or synthesize **Windows keyboard** input when running in PC passthrough / keyboard-replacement modes.

The finalized reference implementation is the **dual-volume 2x2x2 typing widget** (`TwoZoneCubeController`). Several layouts of various node counts, matrix types, and letter positions were tried and then deprecated in favor of this 2x2x2 matrix for each hand.

</details>
</blockquote>

---

<blockquote>
<details>
<summary><b>📜 Background</b></summary>
<hr style="border: 1px solid gray;">

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">The Point of Inception</span></summary>

Lexting was invented in January 2020 by AJ Campbell (scifiuiguy on GitHub). It was originally born out of his attempt to build a 3D visual programming language called Atomic. In the first week of developing Atomic, it became very clear that an iconographic node-based 3D programming language (a 3D VPL) was going to need a lot of text entry capability despite trying to turn all text-based code into 3D clusters of simple geometry, especially regarding value assingment for string variables. Like many other structures that form complex clusters in 3D, the Atomic project exposed the need for a new kind of XR interface. 3D VPLs will feature synapse-like content throughout the field, requiring a user to engage with complex groups of 3D objects all at once while standing up in an open roomscale space without a desktop in the way. This use case laid bare the weakness of floating QWERTY, and of the entire raycast+WIMP paradigm.

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">Floating QWERTY, A Familiar Problem</span></summary>

Having worked at Magic Leap, AJ was familiar with how poorly floating QWERTY keyboards perform in spatial computing. He struggled with floating QWERTY jank for years, building multiple typing alternatives along the way. No previous prototypes felt competitive with physical QWERTY, but AJ knew **SOMETHING** was out there in the ether, some overlooked idea that would unlock competitive typing speed via 6DOF hand tracking. When he had the spark of the idea for Lexting, he had no idea it would change his entire view on XR interface design, but that change in mindset is crucial for everyone to prepare for the faster throughput XR needs to compete with desktop computers across the board.

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">XR 1.0 Interfaces</span></summary>

AJ finds **raycasting** useful solely as a backwards compatibility tool for 2D legacy app support in XR. Most of his modern interface design work is inspired by the Lexting project to now feature **volumetric isotropic elements** instead of raycast cursors on flat planes. AJ believes **raycast cursors on flat-surface-based WIMP metaphors** are the key poor design choice that will make XR 1.0 interfaces look incredibly dated in a few years as they are replaced by **rapid-throughput volumetric isotropic interfaces in XR 2.0**.

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">Lexting was the First 3D Isotropic Text Entry Solution</span></summary>

![Lexting matrix palm control — 24 letters in 3 palm positions](images/vomp.png)

Lexting was the first fully volumetric isotropic (VOMP) interface AJ ever designed. The idea is not new, but it **IS** a forgotten art. Volumetric isotropic techniques were popular in 1990s XR HCI research, but they fell out of fashion before XR achieved consumer-friendliness and were forgotten by the industry. Certain false assumptions led to every HMD OEM constraining control to X and Y with raycast+WIMP in every OS interface, and then application developers took their lead. We all built raycast+WIMP into the core of almost all XR interfaces. The enitre community (Academia and Industry) went **down the raycast+WIMP rabbit hole**. Lexting is a prime example to show why **it was the wrong rabbit hole**.

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">Highest-Throughput Need = 1st Domino to Fall</span></summary>

Text entry is the quintessential use case for which throughput is most needed. The XR industry put floating QWERTY UIs up as the champion interface. AJ stumbled upon long-forgotten isotropic techniques from 90s Academia without realizing it when he created Lexting. The isotropic nature of the UI is the ingredient that absolutely destroys raycast+WIMP UIs on throughout. Floating QWERTY vs. Lexting is just one early example of how EVERY raycast+WIMP UI will eventually be trounced by isotropic equivalents in apples-to-apples throughput competition, hence the inevitable transition to XR 2.0 interfaces.

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">We Can't Do The Greatest Things in XR Without Higher Throughput</span></summary>

3D VPLs and other complex data visualization tools require a better interface than raycast+WIMP. Floating QWERTY and any raycast-based UI will ruin the flow of any fast-paced enterprise system that contains dozens-to-thousands of interactable items per field. XR 2.0 will bring **data cluster management capability** because newer interfaces will enable the prerequisite higher level of throughput. 

But the cart can't come before the horse. That's why AJ sidelined the Atomic project years ago to solve the QWERTY problem instead. Little did AJ know COVID was about to hit the world like a bomb, leaving an opening for Lexting to take over his every waking thought for two years.

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">All For Nothing?</span></summary>

Unfortunately, after two years of changing the layout over and over until it felt perfect, COVID had sent the entire XR industry running for the hills. It felt as though very few people were interested in trying the private beta once it was finally approaching a stable state. The disinterest was a wild contrast to the fervor of the 20-teens, but AJ assumed the XR market would roar back to life one day, as it always has in past cycles. He decided to shelve Lexting until that day felt closer.

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">Are We There Yet?</span></summary>

The next XR hype cycle feels closer now in 2026. We have world-meshing HMDs that are **almost sunglasses form factor** now, whispers of **XR app multitasking** on the horizon (an absolute necessity for XR adoption in offices), and **containerization** has taken the cloud by storm, unlocking edge compute bottlenecks. The technical ingredients are lining up for XR 2.0. Now we just need wicked-fast throughput in all of our UIs. AJ told a few people he'd open-source Lexting one day, since there were dozens who expressed interest without any marketing. In Q4 2026, it's finally time. Let's do this!

</details>

</details>
</blockquote>

---

<blockquote>
<details>
<summary><b>⚙️ How Does It Work?</b></summary>
<hr style="border: 1px solid gray;">

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">Warm Up: Breathe In The Nature of Your Arm's Flexing Capabilities</span></summary>

The elbows should always be near the ribs, but not tucked or pressed into the body. Just like the hundreds of drum students AJ taught when he was in college, he encourages anyone using Lexting to start by rolling those shoulders out and shaking those elbows loose so you can feel them flopping lifelessly. That looseness is how the elbows should stay. Hold on to that relaxation as you put your hands into starting position. It's scientifically proven that we all flex a whole bunch of our muscles for no reason whenever we try something new, so it's best to start each Lexting session with a quick reminder to shake all of that tension out before you begin. Every shoulder muscle should be ready for bed through the entire session. Just remember: floppy elbows are good. Only a tiny flex of the biceps is needed to bring hands up into starting pose.

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">Starting Pose</span></summary>

The starting pose is elbows completely neutral, and the elbows are never meant to move more than three inches forward or three inches back during Lexting use, for a total z-depth range of 6". Neutral elbow should put cursors directly into the center core of each hand node in the UI. If not, then the UI or the body needs to adjust. The default body-relative position of the UI will be customizable to suit each user's preferences in a future version of Lexting, but for now the body offset is globally set per-application. The elbow never moves laterally away from the ribs, only forward and backward. Lateral elbow motion flexes the deltoid (shoulder cap) for absolutely no reason.

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">Starting Hands</span></summary>

From neutral elbows, you point both wrists and all fingers out straight ahead, palms facing each other. This palms-sideways position is the absolute most relaxed/unflexed position for your ulnar wrist muscles, which is important for Lexting, since you twist the wrists to activate modes.

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">Wrist Warm-up</span></summary>

Before trying to type, release all finger tension. The fingers will curl slightly, pointing toward each other. Now feel the wrist muscles flex as you turn both palms downward (pronate). Feel them release back to sideways. Feel them flex to turn palms up (supinate). Feel them release to sidways. Sideways is home because sideways is muscle release.

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">Grab - Like Catching Butterflies</span></summary>

The grab gesture may seem like more work than an index-to-thumb pinch, but actually grab is cognitively perhaps the easiest thing you can do with your entire body. It's the very first gesture we learn in the womb. As early as 12 weeks old, we deveop the palmar grasp reflex where our hands train to close all fingers around anything that touches them. The umbillical cord teaches us to grab. In contrast, we don't learn the dexterity for single-finger pinch until 9-12 months of infancy, which is why, even now, if you try your hardest to move just one of your inline fingers, the other fingerss want to move also. Moving just one finger requires muscle memory training, whereas a whole-hand grab is the absolute root gesture built into your motor cortex. 

Take it from a former drum teacher... you can repeat a good grab all day long rapidly with no fatigue if you do it correctly. You just need to remember to make it like catching a butterfly. Close the four inline fingers against your palm as fast as you can, but don't crush the butterfly. You may hear the cushions of each finger slap against the palm. Do the gesture over and over quickly. Try to make it fast yet silent. The only way to achieve speed and silence is to do it so softly that a buttefly would be safe inside that grip.

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">The UI</span></summary>

Each hand alone has an 8-cell 2x2x2 cube to itself, which displays eight letters at once, one in each cell. Pronate to change to a different set of 8 letters. Supinate to change to yet a different set. These three wrist positions give you 24 letters. The final two letters in the English alphabet are the least common in the dictionary (X and Z) so we place them in the UI's overflow area, which you can access by turning the palm slightly forward with fingers pointing slightly upward. X and Z become avaialble in the overflow area (the top rear two cells).

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">Basic Activation</span></summary>

To activate a node, you can set Lexting in either **Pinch Mode (index-to-thumb)** or **Grab Mode (close all four fingers against the palm)**. AJ prefers Grab Mode because it enables all four inline fingers to work together, which requires less coordination. All four inline fingers WANT to move together, and you have to train muscle memory to coordinate them apart. In Pinch Mode, a pinch types a single letter. In Grab Mode, a grab types a single letter. This document from here on will only mention grab for activation. That said, if you prefer Pinch Mode over Grab Mode, it is a toggleable option. * Pinch mode not available in 1.0 - coming soon

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">Word Mode</span></summary>

Lexting is built around two phases: **word mode** (assemble a root word by grabbing the first four letters) and **finalization mode** (choose the word type, grammar, and punctuation). Word mode and finalization mode happen sequentially in a single gesture to complete one word per gesture.

Start with a **Grab-Hold** in both hands when you're hovering over the first two letters of your word. Initial output appears above the **volumes** in the UI widget. You can add a **third and fourth** letter by dragging either hand. The dictionary filters to the top result in real time. Releasing the left grab while holding the right to exit Word Mode and enter Finalization Mode.

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">Finalization Mode</span></summary>

When eight or fewer roots match, matching words fill the **left volume** as **nodes**. Hover a root word with left hand, set **conjugation** with **dual wrist orientation**, and choose **punctuation** from **nodes** with the **right hand**. Release the remaining grab to **submit** the word.

</details>

</details>
</blockquote>

---

<blockquote>
<details>
<summary><b>⌨️ Why not QWERTY?</b></summary>
<hr style="border: 1px solid gray;">

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">Floating QWERTY</span></summary>

The target competitor is not physical QWERTY nor projected virtual QWERTY nor stenography, although Lexting draws influence from them all, and it **COULD** theoretically act as an alternative to any of them except stenography since steno is the speed king. Although Lexting can rival all the others on speed, the nemesis Lexting aims to replace entirely is floating virtual QWERTY. Floating QWERTY is the only option other than Lexting that works in mid-air, and Lexting has an order of magnitude higher throughput.

</details>


<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">QWERTY versus Stenography</span></summary>

Flat **floating QWERTY** in XR is a royal pain even for the occasional one-off keyword search, but it is an absolute deal-breaker for enterprise productivity typing, whereas **Stenography** is to go-to professional tool that requires years of training for best-in-class throughput, yet most office workers can't cross its huge learning curve or deal with its expensive closed-source hardware. Lexting aims to borrow techniques from both QWERTY and steno to create a **best-of-both-worlds on speed versus ease to learn**. Lexting uses steno-style chording techniques to destroy floating QWERTY on throughput. It possibly competes neck-and-neck with physical QWERTY, though the proof won't be in the pudding until Lexting has hundreds of power users. Lexting is easier to learn than QWERTY because it requires manual input of no more than four letters per word, let alone **MUCH** easier than Stenography which requires years of rote memorization.

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">Spatial Computing in Mid-Air</span></summary>

Productive rapid spatial text entry **IS** possible within the volume in front of your upper torso—but not on a virtual floating QWERTY panel. Vice versa, You **COULD** use Lexting at a physical desk, but there will tyipcally be little need when physical QWERTY is already there and familiar in most cases. Lexting provides a 3D widget **attached to the upper body** so it works **sitting, standing, or walking,** making it the most flexible competitive option. That said, roomscale standing with no table in the way is its default use case.

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">Occlusion and Periphery</span></summary>

Poking individual keys with tracked fingers means your hand covers the very target whose hover and selection highlights are crucial peripheral indicators for picking up speed. Mobile devices use popover tooltips to reveal whether you hit the right key, but that only works when the line of sight is inches away from the output text that is supposed to retain eye focus. Lexting uses an offset **hand cursor** and **volumetric nodes** so selection stays perfectly perceptible, making "touch-typing" feasible even though there's nothing physical to touch. It's periphery typing instead of touch-typing, but the goal is identical: let the eyes stay on the output. Volumetric isotropic controls let you place the cursors IN the nodes, not on them (volume-based not surface-based), and unique hover/selection aesthetics plus audio cues are geared toward aiding peripheral control. Lexting expects sightline to stay on the output while the widget provides crucial peripheral feedback that doesn't even need a glance.

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">Isotropic 3D Layout</span></summary>

Unlike QWERTY, Lexting letters live on a **cubic 3D lattice** surrounding starting position in all 3D directions. Isotropic layout maximizes adjacency, leading to smallest possible hand travel distance, which yields top throughput and ergo comfort.

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">The Layout is Designed For Error Prevention</span></summary>

The eight-cell multi-choice widget with a neutral core was chosen after many iterations of various layouts, many of which performed at high speed but killed their own total throughput by being too error-prone. The eight-cell system is the perfect Goldilocks arrangement for 3D hand motion. It eliminates all overshoot and undershoot errors because, for each node-to-node motion, there are no intermediate stopping point options, which means it's nearly impossible to overshoot your target even without looking. Beginners can move their hands in big, exaggerated actions and still not miss. Power users can practice shrinking the total travel distance over time to pick up speed. In stark contrast, there is no way to use floating XR QWERTY without looking at the keyboard. Eight-cell radial isotropic layout unlocks the ability to leave gaze on output. Though the UI presents cubic mesh geometry in the widget, under the hood the system is driven by high-performance radial collision detection with an ideal number of sphere subdivisions.

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">Chordal Throughput</span></summary>

Floating QWERTY in VR is still largely **one symbol per discrete action**. Without a tactile surface to work against, it can never match even a fraction of physical QWERTY speed. Chordal alternatives are a necessity to get that speed back. Lexting assembles up to **four letters per dual-hand gesture** in Word Mode (which engages as soon as the user begins using two hands in tandem). It's like snatching a word out of the air by grabbing four letters all in one quick motion. The word resolves from a **dictionary**—often appearing immediately, or presenting a short list of word choices. This is a hybrid best-of-both-worlds between QWERTY and Stenograophy. It's a chordal system with all the speed of QWERTY without the years of memorization needed for stenography.

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">Language and form, not just alphabet</span></summary>

Conjugation and punctuation are **first-class gestures** (wrist pose + right-hand **volume**) that can be baked into each word in the same gesture that created the word, making extra prefixed gestures, postfixed gestures, extra letters, and modifier keys unnecessary.

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">Lexting Knows Its Niche</span></summary>

Lexting does **not** claim physical QWERTY is useless in XR. AJ assumes physical QWERTY will remain king as long as there is a flat desktop available on which to place the physical keyboard. That said, since Lexting Word Mode requires (at most) one small wrist rotation plus one finger gesture per word with no physical backstops causing impact micro-traumas, Lexting is theoretically much ergonomically safer than physical QWERTY despite having competitive speed. That doesn't mean everyone will switch overnight, but it MIGHT mean that it would be healthier for their bodies to do so.

AJ also finds projected virtual QWERTY (tabletop QWERTY without the physical keys) to be an interesting solution as well, although it seems like a vast majority of its use cases are better served by physical QWERTY since both require a desktop. The author of Lexting imagines a future for most offices where rolling standing desks enable everyone to bring a physical QWERTY keyboard anywhere in the room while engaging with volumetric content.

Sometimes, even a small rolling desk will feel "in-the-way." There must be a way to continue typing rapidly in mid-air. AJ considers Floating QWERTY to be a poor interface that Lexting should replace entirely, and then it can be an optional alternative to the other QWERTY forms. If Lexting gains only 20 million power users by 2080, it will have grown faster than QWERTY did. By then, who knows if we'll still have 2D screens at all, let alone QWERTY keyboards? If everything has become 100% spatial by then, how text at all? Floating QWERTY only? Yikes. We need something better to replace floating QWERTY.

</details>

</details>
</blockquote>

---

<blockquote>
<details>
<summary><b>📈 Isn't There A Big Learning Curve?</b></summary>
<hr style="border: 1px solid gray;">

There **IS** a learning curve, but it's a shorter curve than **QWERTY** and a MUCH shorter curve than **Stenography** even though it performs like a best-of-both-worlds between the two.

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">Far fewer total hand motions</span></summary>

Unlike QWERTY, you don't seek ONE-letter-with-ONE-stroke. You grab four letters all at once in a single stroke. Lexting is much closer to Stenography in this fashion, since it is intended to be chordal by default for most gestures. Via **word mode** (i.e. two hands working together for one gesture), you snatch just enough info to steer the **dynamic dictionary** toward your word, and then that word is always in the same spot in the UI. Finalization (subtle twists of the wrist) enables you to postfix your word before you let go of that same gesture. One stroke gets you a whole word every time.

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">The eight-node volume is deliberately forgiving</span></summary>

Each hand’s **2×2×2** grid prevents overshoot, which is common in almost any other layout in 3D space, including QWERTY. Beginners can use **large, exaggerated** hand paths and still land in the correct node; speed comes from recognizing those paths can be shortened over time.

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">Chordal speed without memorization tax</span></summary>

Stenography pays off with extreme speed, but it demands **years of chord memorization** before it feels natural. With Lexting, you only memorize the letter positions, just like QWERTY, but then Lexting let's you chord like steno right away. Instead of requiring you to know thousands of chords beforehand, you just need to know the first four letters, and your word appears. If you've never typed it before, you can glance down to see where it is among the eight node positions. It will always be in that spot, so your hand will automatically go there after you've typed that word a few times. After a while, you'll learn to simply fish your hand around the eight nodes of the UI when typing a word you've never typed before so your hand learns to discover the correct word position without your eyes leaving the output. Lexting takes chordal patterns from a stenography book and bakes them into your spatial muscle memory as you practice typing, rather than making you study a stenography book for years, like learning a whole new language.

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">Honest Expectations</span></summary>

Lexting is much like QWERTY in that you can peck a few letters out at a time right away, but unlocking rapid speed takes practice. It will feel slow at first, then **step-change faster** once word mode, finalization, and peripheral hover feedback start to enable fluid gestures, then gesture sequences. Lexting is geared toward early adopters of enterprise XR who love the idea of working with the whole room as their canvas, on their feet, rather than trapped in a cubicle staring at a 2D screen.

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">Practice After the Intro</span></summary>

After the intro, **SKIP** leaves and, two seconds later, three matching buttons take its place: **Alphabet Practice**, **Word Practice**, and **Sentence Practice**. They stay up during freestyle, and they come back on later launches even when the intro is skipped. They are timed drills for letters, words, and a full sentence, with a saved best time, **BACK**, and **TRY AGAIN**. How the intro and each practice drill behave is under [Tutorials](#tutorials).

</details>

</details>
</blockquote>

---

<blockquote>
<details>
<summary><b>🧪 What exists in this repo?</b></summary>
<hr style="border: 1px solid gray;">

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">Core dual-volume typing UI</span></summary>

Main scene: [`Lexting_Unity_Plugin/Scenes/main_01_twozone.unity`](Lexting_Unity_Plugin/Scenes/main_01_twozone.unity) (same content as the legacy monolith scene). In-editor documentation for architecture and input setup is stored on **`Descriptor`** components in that scene (large `description` text areas—summarized under [Repository Layout](#repository-layout) and [Architecture](#architecture)).

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">Input boundary (OpenXR target)</span></summary>

**Target design:** One **OpenXR** input boundary feeds **`SpatialGestureInput`** (hand/controller poses, gestures, session lifecycle). Everything above that layer—two-volume typing UI, dictionary, hotkeys, output—is runtime-agnostic.

**This repo today:** `LextingInputModuleManager` still exposes legacy **`QUEST_*`** paths alongside **`OPEN_XR`**. Passthrough modes forward text to a Windows PC over the network. The **target** is **OpenXR-first** wiring end-to-end (see [Platform targets](#platform-strategy)).

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">English dictionary & conjugation</span></summary>

JSON word lists under `Scripts/EnglishDictionaries/Resources/` feed `LextingDictionary` (four-tier prefix lookup). `LextingConjugationState` maps two-hand wrist poses to grammatical forms during finalization. See [`docs/conjugation_algorithm.md`](docs/conjugation_algorithm.md) for the designer-facing word mode and finalization workflow. It was determined during early R&D that an approximate 10K-word dictionary fits in the default Lexting interface without paging. Even though 100s of 1000s of exotic words exist in English, the first prototype of Lexting is intended to achieve conversational texting with the most popular 10K words in English, along with the ability to add custom words to the dictionary. Larger dictionaries that support paging will be implementaed in the future.

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">Demos & tooling</span></summary>

* **QWERTY_Sim** — visualization / comparison demo (`_Scenes/QWERTY_Sim.unity`).
* **Streaming / MLAPI** — experimental Quest→PC streaming (much of the MLAPI code is commented out; see [Streaming & PC passthrough](#streaming)).
* **Tutorial** — in-scene tutorial driven by `TutorialManager` and pop-gun gestures.
* **Speed tests** — `SpeedTestManager` for throughput experiments.
* **Implementation plan** — [`0.2.0` → `1.0.0`](docs/implementation_plan.md) active path (Unity plugin → OpenXR refresh → Meta Start); **`0.1.0`** Quest baseline complete.

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">BETA Limitations</span></summary>

The **Unity SDK** is avaialble in 1.0. **Unreal SDK** and **OpenXR Direct SDK** will be avaialble in 2.0. Lexting is currently in Beta (pre-1.0). A few primary features have yet to be implemented in full:

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">Long-Word Drill-Down</span></summary>

A small number of words have more than eight potential results once the first four characters are selected. If there is only one option for a given 5th letter, that full word displays in the UI during Finalization. If there is more than one remaining option for that 5th letter, the first five letters plus "..." display. The left hand hovers the node. While a stem is hovered, the interim output shows that node text, such as **cons...**. Releasing Finalization on a stem prints the first headword of that group. To drill down, grab and release the hand that is still open, whether that hand is the left or the right. That is the same grab-release as a cycle tap, and the drill follows the left-hand hover. The release leaves that hand open, so another cycle tap can follow. **intern...** uses that same grab-release. A page that still has more than eight choices shows seven nodes and a final **...** node for the rest.

Nine roots still have more than eight headwords. Each dropdown lists those headwords.

<blockquote>

<details>
<summary><b>comp</b></summary>

comp, compact, company, Compaq, compare, compatible, compensate, compete, competition, compile, complain, complement, complete, complex, complicate, compliment, comply, component, compose, compound, comprehend, compress, compromise, compute, computer

</details>

<details>
<summary><b>comm</b></summary>

comm, command, commandment, commemorate, comment, commerce, commit, commodity, common, communicate, communication

</details>

<details>
<summary><b>cons</b></summary>

conscientious, conscious, consecutive, consent, consequence, conserve, consider, consist, console, consolidate, consort, consortium, conspire, constant, constitute, constrain, construct, consult, consultant, consume

</details>

<details>
<summary><b>cont</b></summary>

contact, contain, contaminate, contemplate, contemporary, content, contest, context, continent, continue, contract, contrary, contrast, contribute, contributor, control, controversy

</details>

<details>
<summary><b>disc</b></summary>

discharge, discipline, disclaim, disclose, disco, discount, discover, discrete, discriminate, discuss

</details>

<details>
<summary><b>inte</b></summary>

integer, integration, intel, intend, intense, interact, interest, interface, interfere, interim, interior, intermediate, intern, internal, international, internet, interpret, interracial, intersect, interstate, interval, intervene, interview

</details>

<details>
<summary><b>port</b></summary>

port, portable, portal, porter, portfolio, portion, Portland, portrait, Portsmouth, Portugal

</details>

<details>
<summary><b>reco</b></summary>

recognize, recommendation, recon, reconnaissance, reconsolidate, reconstruct, record, recover, recoverer

</details>

<details>
<summary><b>tran</b></summary>

trance, trans, transact, transcribe, transexual, transfer, transferal, transform, transition, translate, transmit, transparent, transport

</details>

</blockquote>

**inte** does not use a sixth letter. Finalization shows **integer**, **integration**, **intel**, **intend**, **intense**, and **inter...**. Drilling **inter...** shows **interact**, **interest**, **interim**, **interior**, **intermediate**, **interpret**, and **interracial**. The remaining **inter** headwords are on **intx**: **interface**, **interfere**, **intern...**, **intersect**, **interstate**, **interval**, **intervene**, and **interview**. Drilling **intern...** shows **intern**, **internal**, **international**, and **internet**. **intx** uses the normal right-hand punctuation, not the macro **+** / **-** set. **port** is nine choices, and **trans** is twelve headwords, so each of those pages uses a final **...** node for the rest.

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">2D Cursor/Caret Control</span></summary>

Control of the 2D caret in a future version of Lexting will turn Lexting into a full-blown word-processing tool rather than just a rapid text input tool. The Caret Control is accessed via Hotkey, and while some of the other Hotkeys e.g. COPY are quite easy to implement, they will not be very useful without a Caret Control to highlight text to copy first. Therefore, most of the Hotkey systems are considered Pending in Beta as they await Caret Control. Horizontal caret motion maps hand travel to the **width of the focused output receiver** (the subscribed **`InputField`** text area), not a fixed character count—so font and wrap changes do not change how far the hand must move across a line.

* Caret Control now included as of v0.6.0

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">PC Streaming</span></summary>

PC streaming sends Quest text to `LextingBackgroundService` on a paired Windows PC. The public tutorial APK leaves streaming off. Setup, pairing, and the UDP port are in [`docs/pc_streaming.md`](docs/pc_streaming.md).

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">Dictionary Mods</span></summary>

The intent is to eventually provide users of Lexting the abilty to modify the dynamic dictionary, since it currently consists of only the 10K most popular English words on the internet. There are millions of English words, but frankly, most of them are esoteric jargon that would gum up the functionality of Lexting. However, some professionals in certain fields may find that lots of specific key terms in their field are missing from the default dictionary. The JSON format of the dictionary is open-source and anyone can modify it manually, but the goal is to include an interface that facilitates easy bulk dictionary mods when Lexting comes out of Beta.

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">Finalization Shortcuts</span></summary>

The primary Finalization Shortcut (**Auto-Space**) is already in place in Beta. Because most typed words will end with a SPACE, Finalization Mode always begins assuming you want SPACE even if you happen to be hovering something else. This makes rapid Word Mode typing easier and faster for a vast majority of words. However, it can become annoying a few scenarios. For instance, if the last word of a sentence is "dog" and you want to place a period after the 'g'... the UI will assume you want a SPACE by default because it doesn't know you want to complete the sentence, yet g is in the same location as the period in the UI, so you're already hovering the period when Finalization begins, but the period doesn't print unless you exit that node and reenter it. This is true for any word that ends in 'k' or 'i' as well because 'k', 'i', and 'g' all share the same node as PERIOD. The same is true for words ending in 's', 'm', or 'w' when followed by a COMMA. Because this annoying exit+reenter action is necessary for these edge cases in Beta, the final version of Lexting will include a power-user gesture to solve this upfront. If the UI is in Pinch Mode, then the user can opt to use a grab in the right hand to turn off **Auto-Space** for just that word, which will allow them to access the punctuation directly. Vice-versa, if the UI is in Grab Mode, then the user can opt to use a pinch in the right hand to turn off **Auto-Space**. This will enable power users to dodge the exit-reenter edge case and type faster.

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">Capitalization Shortcuts</span></summary>

When Lexting graduates out of Beta, it will have a toggleable option to use Secondary (Middle Finger) Pinch Tap to capitalize a single letter without needing to toggle the CAPS-1 key first.

</details>

<details>
<summary style="font-size: 1.15em; display: list-item;"><span style="font-weight: 600;">Macros</span></summary>

Grab-time macro finalization (e.g. **`ii`** with group/`+`/`−` tables) is implemented in the plugin via **`macro_groups.json`**; the hotkey **Macros & Emojis** menu remains stubbed. See [Macros (planned)](#typing-workflow) under Word Mode & Finalization for lookup order and UI layout.

* Macros are implemented as of v0.6.0
* Included Macros:
  * ii = "I ", "I can ", "I do ", "I should ", "I could ", "I will ", I would ", "I am ", "I am going to ", "I'm going to ", plus all past tense and negative forms of the same
  * hh = "he ", "he can ", etc.
  * ss = "she ", "she can ", etc.
  * tt = "they ", "they can ", etc.
  * ww = "we ", "we can ", etc.

</details>

</details> 
</blockquote>

</details>

<hr style="border: 1px solid gray;">

<a id="architecture"></a>
<details>
<summary><b>🏗️ Architecture</b></summary>
<hr style="border: 1px solid gray;">

<blockquote>
<a id="platform-strategy"></a>
<details>
<summary><b>🎯 Platform Targets</b></summary>
<hr style="border: 1px solid gray;">

Lexting is built for **near-field, two-hand** input—the form factor where spatial word entry pays off. OpenXR is the integration layer emerging across the OEMs that will enable long-term cross-platform compatibility long into the future.

The long-term product shape is the **Lexting OpenXR SDK**: hand-tracked typing logic, gesture semantics, dictionary/word pipeline, and output events implemented **once**, on top of **OpenXR** session and hand/controller APIs. **Engine projects are front-end integrations** of that SDK—not separate platform forks.

* **Today (`0.2.0`):** **`Lexting_Unity_Plugin/`** UPM package (reference scene **`main_01_twozone`** under **Packages → Lexting**). Legacy monolith [`Lexting_Unity/`](Lexting_Unity/) may still be used for Quest builds until the greenfield host replaces it.
* **Goal:** a matching **Unreal Engine** reference prototype that uses the **same SDK**, so teams can evaluate Lexting in either editor without reimplementing typing behavior.
* **Beyond engines:** any **app or ecosystem that already supports OpenXR** should be able to host the SDK with comparatively thin glue (native, custom engines, enterprise shells, etc.)—the SDK is the portable core; Unity and Unreal are the first-class **sample hosts**.

<blockquote>
<details>
<summary><b>Why OpenXR?</b></summary>

* **One runtime contract** for head pose, hands, controllers, and (where exposed) session and composition—instead of N duplicate SDK forks in the typing stack.
* **OEM convergence:** Meta, Samsung, Valve, XReal, and others ship or plan **OpenXR runtimes**; successful hardware roadmaps align with the spec, not proprietary input silos.
* **Portable core:** Two-volume typing, word assembly, dictionary, and hotkeys belong in the **Lexting OpenXR SDK**; Unity/Unreal layers supply scene graph, UI widgets, and editor workflow only.
* **Integrator freedom:** If your product already loads an OpenXR runtime, you integrate **Lexting** at the SDK boundary—not by porting a whole Unity project.

</details>
</blockquote>

<blockquote>
<details>
<summary><b>Layered architecture (target)</b></summary>

```mermaid
flowchart TB
  OEM[OEM headsets and glasses] --> OXR[OpenXR runtime]
  OXR --> SDK[Lexting OpenXR SDK]
  SDK --> UnityFE[Unity front-end prototype]
  SDK --> UnrealFE[Unreal front-end prototype]
  SDK --> Host[Any OpenXR-capable host app]
  UnityFE --> UXu[Unity UI and scenes]
  UnrealFE --> UXue[Unreal UI and levels]
  Host --> UXh[Host-native UI]
```

**Meta Quest** remains the **primary dev kit and perf baseline**, accessed as **Meta’s OpenXR runtime**—not as a parallel long-lived platform branch in Lexting.

In this repository, the SDK boundary is **still co-located with the Unity C# codebase** (`SpatialGestureText.*`). The **target** is a hardened SDK boundary that an Unreal front-end (and other hosts) can call through the same OpenXR-facing API.

</details>
</blockquote>

<blockquote>
<details>
<summary><b>Honest gap — what this repo still does</b></summary>

The open-source snapshot predates the consolidation pass:

* **Only the Unity front-end** is present; **Unreal** and standalone **SDK packaging** are roadmap deliverables, not folders in this tree yet.
* **`InputMode.QUEST_*`** and **`OculusHandInput`** still drive most Unity scenes and tests.
* **`InputMode.OPEN_XR`** exists but is not yet the single blessed path in docs, prefabs, and CI.
* Unity packages in [`manifest.json`](Lexting_Unity/Packages/manifest.json) need alignment with **current OpenXR** feature sets (hand tracking, interaction profiles, extensions).

That mismatch is intentional to document: **this README states the OpenXR-first architecture; the tree reflects the current Unity prototype.**

</details>
</blockquote>

<blockquote>
<details>
<summary><b>OEM runtimes we optimize for (via OpenXR)</b></summary>

Hand tracking quality and SKU availability vary; Lexting does **not** fork the UI per vendor. Each row is the **same OpenXR integration path** unless noted.

| OEM / device line | OpenXR notes |
|-------------------|--------------|
| **Meta Quest** (current gen and successors) | Default **development and perf** runtime; validate every release here first. |
| **Samsung Galaxy XR** | **Android XR / OpenXR**; same adapter as other OpenXR Android runtimes when hand APIs stabilize. |
| **Steam Frame** | **OpenXR on SteamVR**; PC VR runtime, shared with other Steam OpenXR devices. |
| **Meta VR Glasses** | **Meta OpenXR stack** when retail glasses expose standard hand or companion-controller input. |
| **XReal Aura** | **OpenXR** plus documented vendor hand extensions mapped into the adapter; glasses fit Lexting’s offset hand cursors well. |
| **Snap Specs** | **Not OpenXR-compatible yet.** The **Lexting OpenXR SDK** will support **Snap Specs as soon as Specs conforms to OpenXR** (or exposes equivalent standard hand/head data). Until then: **roadmap only**—no Specs-specific plugin in this repository. |

</details>
</blockquote>

<blockquote>
<details>
<summary><b>Integration principle</b></summary>

**Do not rewrite typing logic for new hardware or new hosts.** Extend the **Lexting OpenXR SDK** so OpenXR session/hand/controller data flows into the same gesture and word-entry state machine; **Unity** and **Unreal** front-ends only render UI and forward engine-specific text output.

Third-party **apps that already support OpenXR** should integrate the SDK directly when they do not need a full engine sample—same OpenXR boundary, thinner host layer.

Bespoke non-OpenXR shims are **exception-only** (e.g. pre-OpenXR Specs). They belong outside the SDK core and should be removed when the runtime ships conformant OpenXR hand interaction.

</details>
</blockquote>

</details>
</blockquote>

---

<blockquote>
<a id="tutorials"></a>
<details>
<summary><b>🎓 Tutorials</b></summary>
<hr style="border: 1px solid gray;">

The intro runs first. When it ends, **SKIP** hides, and two seconds later the three practice buttons appear in that same spot. They stay up during freestyle, and they come back on later launches even when the intro is skipped. The keys stay the same size as **SKIP**. The three practice names print on two lines, the drill word and then **Practice**, and a best time sits under that. The font can shrink if the words are too big. A running practice drill replaces them with **BACK**. Finishing one shows **BACK** on the left and **TRY AGAIN** on the right. A timer sits just above the output, with its right edge aligned to the output’s right edge. It stays at **0:00** until the first grab, then counts up, and shows two-digit minutes after ten minutes. When a best time exists, a matching **Best: XX:XX** label sits above the timer on that same right edge and does not tick. The timer stops at the end, and the fastest time is kept. After a drill has been finished once, that time appears under the button label as **XX:XX**, and the next attempt opens with **“Your previous best time was XX:XX. See if you can beat it!”** for 3 seconds.

<blockquote>
<details>
<summary><b>Intro Tutorial</b></summary>

The intro is a sequence of messages on the output. It starts with both hands open, palms facing. It then shows the left hand closing, and the right hand closing. Grabbing before that demo plays the close on that hand immediately. After the right-hand grab, the cube and the output appear, and **SKIP** sits below the cube.

You type **t**, turn the palm up to reach **h**, turn the palm down to reach **e**, then learn the palm-forward pose while completing **fox**. Back-word clears **fox**. Word mode builds **the**, then **tantalize**, including finalization for a conjugated form. The wrap-up holds, then the tutorial dismisses into free typing.

**SKIP** jumps to that wrap-up. The grab bumps **SKIP** only, even when that hand’s cursor direction still points at a letter such as **U**, and the bump plays on the grab before **SKIP** disappears.

</details>
</blockquote>

<blockquote>
<details>
<summary><b>Alphabet Practice</b></summary>

**Alphabet Practice** asks for each letter in order, left hand then right hand, from **a** through **z**. The first messages are “Type the letter 'a' with the left hand.”, “Good, now type 'a' with the right hand.”, and “Good, now type 'b' with the left.” The same “Good, now type …” pattern continues through **z** with the right hand. Accepted letters stay in the output, so the field grows **a**, **aa**, **aab**, **aabb**, and so on.

From **b** on, looking at the output is part of the drill. You may look down before you type, but the letter is printed only while you are looking at the output field. If you type while looking down at your hands, the letter is not printed, the preview turns red and says **“Try without looking down”**, and an error sound plays. After **z** with both hands: “Great job! You finished the whole alphabet in XX:XX. Would you like to try again?”

</details>
</blockquote>

<blockquote>
<details>
<summary><b>Word Practice</b></summary>

**Word Practice** replaces the three buttons with **BACK**, **EASY**, **HARD**, and **RANDOM**. **BACK** returns to the three practice buttons without starting a mode. Easy and Hard show a previous best time under the label. Random does not, because each run is a new word and it does not keep a time.

Easy teaches **“the quick brown fox jumped over the lazy dog”** one word at a time. Each message says **Type the word 'the' using word mode (grab w/ both hands together). Type 'the' 10 times to continue.**, with that word’s spelling in the quotes. Each word has to be typed correctly 10 times, and those entries are appended. The field clears when the next word starts. Letters inside a grab are not mistakes. A wrong finished word turns red, the same way the intro tutorial does.

Hard is the same shape for **“The incredible feeling of entering ridiculously long words is exhilarating!”**, and each message uses that same form, such as **Type the word 'the' using word mode (grab w/ both hands together). Type 'the' 10 times to continue.** The first word is **the**, so **CAPS_1ST** is not required. The last word is **exhilarating**, with no punctuation. Random picks one word from the longer-words dictionary and asks for it 10 times, with that same message form. Random has no timer. After those 10 entries, it clears the field and serves another word, and it keeps going until **BACK**. Easy and Hard run the timer until every required word has been typed 10 times, then **BACK** and **TRY AGAIN** appear. From Easy, Hard, or Random, **BACK** returns to **BACK**, **EASY**, **HARD**, and **RANDOM**.

</details>
</blockquote>

<blockquote>
<details>
<summary><b>Sentence Practice</b></summary>

**Sentence Practice** builds **“The quick brown fox jumped over the lazy dog.”** one word at a time, once through. The first message says to grab **CAPS_1ST** so the sentence starts with **“The ”**. The last word message asks for **dog.** After **dog** is grabbed and Finalization Mode opens with **g** in the right hand, a second message says **g** shares its slot with **.**, so the right hand leaves that slot and enters it again to type the period. The sentence stays in the field. Letters inside a grab are not mistakes. A wrong finished word turns red. It uses the same timer, best time under the button, **BACK**, and **TRY AGAIN** as Alphabet Practice.

</details>
</blockquote>

</details>
</blockquote>

---

<blockquote>
<a id="input-modes"></a>
<details>
<summary><b>🎛️ Input Modes & Setup</b></summary>
<hr style="border: 1px solid gray;">

`LextingInputModuleManager` (`[INPUTS]` object in the hierarchy) selects **`InputMode`**. **Integrators should treat `OPEN_XR` as the long-term default** (see [Platform targets](#platform-strategy)). Legacy **`QUEST_*`** modes remain in the prototype tree for compatibility with existing scenes.

| Mode | Purpose |
|------|---------|
| **`OPEN_XR`** | **Target path:** any conformant runtime—Meta Quest (OpenXR), PC VR, Android XR, **Steam Frame**, **Galaxy XR**, **XReal Aura**, **Meta VR Glasses**, etc. |
| `QUEST_HANDS` | *Legacy prototype:* Quest embedded UI via Oculus-specific hand path. |
| `QUEST_HANDS_PASSTHROUGH` | *Legacy:* Quest passthrough; streams text to a **local PC** over Wi‑Fi. |
| `QUEST_TOUCH` | *Legacy:* Quest Touch controllers. |
| `QUEST_TOUCH_PASSTHROUGH` | *Legacy:* Touch + PC passthrough. |

**Default integrator path:** run **Lexting → Setup Scene** in your open scene ([Getting Started](#getting-started)) **after** you already have an **XR player rig** in that scene (e.g. **XR Origin** / XRI rig with head and hand tracking targets). The wizard writes **serialized** scene content only: **`[INPUTS]`** + **`LextingInputModuleManager`** with **Transform** references into **your** rig. The dual-volume typing widget is **not** saved into your scene hierarchy (see Getting Started).

**Advanced / manual:** assign **head**, **left hand**, and **right hand** on **`LextingInputModuleManager`** yourself only if you are customizing beyond what the wizard provides. Legacy prefabs under [`Lexting_Unity/Assets/Lexting/Resources/Prefabs/InputControllers/`](Lexting_Unity/Assets/Lexting/Resources/Prefabs/InputControllers/) (e.g. **`Lexting_OVRCameraRig`**) remain for prototype Quest workflows; new projects should rely on **OpenXR** + the setup wizard.

OEM coverage—including **Snap Specs** once they ship **OpenXR**—is summarized under [Platform targets](#platform-strategy).

</details>
</blockquote>

---

<blockquote>
<a id="typing-workflow"></a>
<details>
<summary><b>✍️ Word Mode & Finalization</b></summary>
<hr style="border: 1px solid gray;">

The following is adapted from [`docs/conjugation_algorithm.md`](docs/conjugation_algorithm.md) and the word-assembly / finalizer class documentation.

<details>
<summary><b>Word mode Basics</b></summary>

* Word mode starts when **both hands begin a grab in rapid succession**. The first two chosen letters produce dictionary candidates (invalid pairs such as `"XX"` do not enter word mode).
* The tentative word appears above the typing **volume(s)**. The **first and second** characters come from the initial grabs on each hand.
* **Third and/or fourth** characters come from moving dragging into a new **node** with one or both hands.
* Releasing one hand but not the other activates **Finalization Mode**.
* **Popular four-letter roots** (`comp`, `cons`, `cont`, `inte`, `port`, `tran`) require **two extra letters** before finalization—with these special cases, releasing one hand and holding the other will continue to show letters rather than entering finalization mode. This is the system's way of telling you it needs a couple more letters to hone in on your word. These situations are quite rare, but you just need pick one extra letter per hand in this case.

</details>


<details>
<summary><b>Word Mode Composition</b></summary>

**Four letters** merge into a grab cluster as follows:

1. First letter can be grabbed by either right or left hand.
2. Second letter must be grabbed by the opposite hand to begin Word Mode.
3. Either hand moves to a third letter.
4. The opposite hand moves to the fourth letter.

The assembler autocorrects accidntal swaps of the 3rd/4th letters when a mistake does not yield a valid dictionary word, which means the user can blast through a sequence at high speed, and the assembler will almost always give the correct combo the user performed the correct order or not. Only the first two letters need to be ordered correctly in most cases.

To lock in selection, the user releases one hand and holds the other, which activates Finalization Mode.

</details>

<details>
<summary><b>Finalization mode</b></summary>

* When eight or fewer roots match the chosen word cluster, the **left** typing **volume** lists root words (alphabetical).
* Hover the desired root **node**. Optionally set **conjugation** with two-hand wrist orientation (see Conjugation section).
* If multiple conjugations exist for the same orientation, **soft-tap open hand** to cycle (paging dots show group size).
* The **right** **volume** offers **punctuation** while finalizing:

| Node layout (right volume) | Characters |
|-------------|------------|
| Top back | `?` `!` |
| Top front | space, no-space |
| Bottom front | `.` `,` |
| Bottom back | `:` `;` |
| Center | `"` |

* Hover a punctuation **node** with the right hand, then **release the remaining soft hold** to commit the conjugated, punctuated word.

</details>

<details>
<summary><b>Macros (planned)</b></summary>

**Status:** Grab-time macro finalization loads `Lexting_Unity_Plugin/Runtime/Resources/macro_groups.json` when dictionary lookup (including 3rd/4th swap) fails. Legacy `macros.json` is deprecated and not loaded. Authoring scratch space: [`docs/macros_groups_draft.json`](docs/macros_groups_draft.json).

**When macros run:** After a **2-, 3-, or 4-letter** grab cluster, if the comp is a **registered macro trigger** it is resolved **before** the English dictionary (so `aa` is not replaced by Aaron). Otherwise the assembler checks the dictionary (including **3rd/4th swap**); if nothing matches, it falls through to macros. Macro mode is cleared when the comp is no longer an exact trigger (e.g. `thye` / `they` after a prior `tt` macro gesture). During finalization scroll/conjugation the word list is frozen (no re-resolve); output follows **macro vs dictionary list slots**, not a stale macro flag alone, so dictionary conjugation does not stack `tt` macro previews.

**How macro records differ from word records:**

* Each macro maps a **trigger** (the grabbed letter combo, e.g. `ii`) to **custom text per conjugation slot**, not dictionary lemmas.
* Finalization **replaces word choice and punctuation** with two new dimensions:
  * **Left volume (up to 8 slots):** **macro groups** for the selected trigger (not alphabetical roots).
  * **Right volume (up to 8 slots):** **macro modifiers** (not standard punctuation nodes).
* **Wrist orientation** still exposes **nine** conjugation poses (same table as [Conjugation](#conjugation)), but each pose selects a **macro variation** inside the hovered macro group—not noun/verb suffixes from the 10K-word JSON.

**Left UI layout (macro groups):** Up to eight groups are shown for the trigger. The first four unique groups fill indices **0–3**. Indices **4–7** repeat those groups in order **2, 3, 0, 1** so each group appears on **two vertical levels** of the cube (e.g. index **0** aligns above index **6**, both showing the same group).

**Right UI layout (modifiers):** **Even** indices show a **`+`** modifier; **odd** indices show a **`-`** modifier.

**Example — trigger `ii` (dual grab, then release left to enter finalization):** The left volume lists four macro groups: **I Present**, **I Past**, **I Future**, and **I Prog. Future** (indices 0–3), then repeats them on indices 4–7 as **I Future**, **I Prog. Future**, **I Present**, **I Past**.

For macro group **I Present**, with the left hand hovering that group, the nine wrist combos combine with the right-hand modifier as follows:

| Wrist combo (1–9) | Right **`+`** | Right **`-`** |
|-------------------|---------------|---------------|
| 1 – 5 | `I ` | `I ` |
| 6 | `I am ` | `I am not ` |
| 7 | `I'm ` | `I'm not ` |
| 8 | `I do ` | `I do not ` |
| 9 | `I do ` | `I don't ` |

The same pattern—macro group on the left, **`+` / `-`** on the right, nine wrist variations—is defined per group in the macro JSON. Other triggers (`im`, `id`, …) follow the same finalization shell with their own group/modifier tables.

</details>


</details>
</blockquote>

---

<blockquote>
<a id="conjugation"></a>
<details>
<summary><b>🔄 Conjugation</b></summary>
<hr style="border: 1px solid gray;">

During Finalization, while the user is choosing the final word root on the left and optionally selecting a punctuation on the right, they can also turn the wrists at the same time to apply suffixes to turn the word from noun to verb, singular to plural, or even adjective to adverb.

| Left hand | Right hand | `ConjugationState` |
|-----------|------------|---------------------|
| relax | relax | 1st-person singular verb |
| pronate | relax | 3rd-person singular verb |
| supinate | relax | present progressive verb |
| supinate | supinate | past verb |
| relax | pronate | singular noun |
| pronate | pronate | plural noun |
| supinate | pronate | possessive noun |
| relax | supinate | adjective |
| pronate | supinate | adverb |

It is possible for two different wrist gestures to spell the same word because English often takes oddball twists. For example, we commonly use an 's' suffix for both 3rd-person verbs and plural nouns **most of the time** but **not always**, which is why we must have distinct gestures for each. Good examples are "ends-in-f-but-nouns-become-'ves'" words like leaf, wolf, loaf, and scarf.

During finalization, `TwoZoneWordListController` reads the active conjugation key from the dictionary JSON for the hovered root **node**.

</details>
</blockquote>

---

<blockquote>
<a id="hotkeys"></a>
<details>
<summary><b>⌨️ Hotkeys</b></summary>
<hr style="border: 1px solid gray;">

Lexting exposes common word processing commands (copy, paste, backspace, etc.) by using the center zone as a drag modifier for all the other zones in the widget. 

### Activating hotkeys (current build)

1. **Grab + Hold** the Hotkey zone in the center of the UI.
2. **Drag** into any other zone. Blue text will show which Hotkey is available for that zone.
3. **Rotate** the wrist palm down or palm up during drag to access 3X as many Hotkeys.
4. **Release** to activate the chosen hotkey.

**Alt**, **Shift**, and **Ctrl** are toggleable, latching on and off.

| Matrix Position | pronate | relax | supinate |
|-----|---------|-------|----------|
| Top-Left-Front | PASTE* | COPY* | CUT* |
| Top-Right-Front | ITALICS* | BOLD* | UNDERLINE* |
| Top-Left-Back | TAB FORWARD* | TAB* | TAB BACKWARD* |
| Top-Right-Back | BACKSPACE | BACKWORD | DELETE |
| Bottom-Left-Back | SHIFT | ALT | CTRL |
| Bottom-Right-Back | UNDO* | CAPITALIZE ONE | REDO* |
| Bottom-Left-Front | SELECT LETTERS* | CARET* | SELECT WORDS* |
| Bottom-Right-Front | MOUSE* | SELECT ALL* | MACROS & EMOJIS* |
| Center | ENTER | NUMBERS | ESCAPE |

* Any Hotkey above with a * is **Non-operational in Beta**.

</details>
</blockquote>

---

<blockquote>
<a id="hotkeys"></a>
<details>
<summary><b>🔢 Numbers and Special Characters</b></summary>
<hr style="border: 1px solid gray;">

You can hover in the center node with palm-up cycle the UI from Alpha-to-Numbers-to-Spechal-Characters and back again.

When in **Numbers Mode**, the eight numbers from 0-7 appear in the primary eight-cell matrix, and you can palm-forward to unlock 8 and 9 in the overflow area just like X and Z in Alpha Mode. Palm down and up switch to the most common special characters (especially arithmetic symbols) while still in Numbers Mode.

When in **Special Characters Mode**, special characters fill the UI for all wrist positions.

</details>
</blockquote>

---

<blockquote>
<a id="streaming"></a>
<details>
<summary><b>📡 Input Streaming Passthrough</b></summary>
<hr style="border: 1px solid gray;">

Input Streaming Passthrough is intended for an XR client that drives text entry on a Windows desktop or a TV from across a room via network-delivered keystrokes.

Although Lexting is in Beta, the Streaming Service is brand new in Alpha. It is experimental and not to be relied upon for real productive work yet.

For PC-side reception, run `LextingBackgroundService` on a PC on the same network as the HMD. The headset discovers that PC, pairs with the code or QR code on the PC, and sends text over UDP. Details are in [`docs/pc_streaming.md`](docs/pc_streaming.md).

</details>
</blockquote>

</details>

<hr style="border: 1px solid gray;">

<a id="control-basics"></a>
<details>
<summary><b>🎮 Control Basics</b></summary>
<hr style="border: 1px solid gray;">

<blockquote>
<details>
<summary><b>🖐️ Wrist Rotation States</b></summary>
<hr style="border: 1px solid gray;">

* **`relax`** — palm sideways
* **`pronate`** — palm down
* **`supinate`** — palm up

![Lexting matrix palm control — 24 letters in 3 palm positions](images/matrix-palm-control.png)

Rotation changes swap which character or command appears on each **node**. The relaxed pose shows the eight most frequently used characters in the alphabet. The pronated and supinated positions show less frequent characters. Turning palm slightly forward causes the rear bottom two letters to toggle to X and Z, which completes the alphabet.

![Lexting left-hand wrist rotation cycle — relax, pronate, forward overflow, supinate](images/wrist-cycle.gif)

**Finalization Mode** takes over wrist functionality at the end of a Word Mode gesture because it assumes the desired letters have all been chosen already, thus it's time to use the wrists to specify conjugation. You can do so with combinations of palm state shared between the two hands:

![Lexting matrix palm control — dual-hand typing volumes](images/wrist_functions.png)

</details>
</blockquote>

---

<blockquote>
<details>
<summary><b>✊ Hand Gesture States</b></summary>
<hr style="border: 1px solid gray;">

| State | Description |
|-------|-----------------------------------------------|
| `Neutral` | Open hand / not grabbing |
| `Activate` | Grab Gesture (all four inline fingers close against the palm) |
| `Drag` | Grab / Hold / Move from one node to another |

</details>
</blockquote>

---

<blockquote>
<details>
<summary><b>🎯 Hand Cursors</b></summary>
<hr style="border: 1px solid gray;">

`HandCursor` tracks an offset point in front of each hand. Lexting Hand Cursors are 100% isotropic, not perspective-projection-based, meaning they move 1-to-1 on X, Y, and Z in identical mapping rather than casting out of the hand like a laser pointer.

![Lexting Cursor Offset Diagram](images/Cursor_Offset_Diagram.png)

</details>
</blockquote>

---

<blockquote>
<details>
<summary><b>↩️ Back-word Gesture</b></summary>
<hr style="border: 1px solid gray;">

Touching the **opposite hand’s middle finger** to the base of the wrist activates **back-word**  A.K.A. it deletes all the way back to the previous space.

![Lexting Cursor Offset Diagram](images/backword_function_infographic.png)

</details>
</blockquote>

---

<blockquote>
<details>
<summary><b>↩️ Caret Control Gesture</b></summary>
<hr style="border: 1px solid gray;">

The following is not implementated but planned for a future version of Lexting. Better Caret Control will allow Lexting to become not just a text entry system, but a rapid word processing system as well.

Just as the Back-Word function is a Hotkey that also has a default hand gesture mapping for quicker access, the **Caret Control** will also have a **rapid-access hand gesture interface** in a future version of Lexting. Rather than use the Hotkey menu to toggle Caret Control on, you'll be able to take instant caret control using **Secondary-Pinch-Hold (middle finger to thumb) + Drag** in either hand. 

**Secondary-Pinch-Hold + Drag** maps local hand **X** across a configurable span of physical motion (default ~8″) to the **full horizontal width of the active output receiver**—the text viewport of the focused **`ZoneFieldOutputReceiver`** / **`InputField`**, not a fixed number of characters per line. Character index at each X comes from Unity’s laid-out glyph positions (`TextGenerator` / per-line geometry), so wrapping and font size only change how many characters fit, not how far the hand travels to sweep the field. Hand **Y** selects the line in multiline fields and moves the caret between wrapped rows.

By default, a **left-hand Secondary-Pinch-Tap-Quick-Release** will act identically to a **Single Arrow Key Press**, moving the caret by one position. The direction of the arrow key is determined by that hand's orientation and relative position in its cube UI. If the orientation is relaxed and cursor is in the left side of the cube UI, the **Secondary-Pinch-Quick-Release** fires the **Left Arrow Key Press**. If the orientation is relaxed and cursor is in the right side of the cube UI, the **Secondary-Pinch-Quick-Release** fires the **Right Arrow Key Press**. If the orientation is pronated, the **Secondary-Pinch-Quick-Release** fires the **Down Arrow Key Press**. If the orientation is supinated, the **Secondary-Pinch-Quick-Release** fires the **Up Arrow Key Press**. This works the same way with either the right or left hand.

**Secondary-Pinch-Hold-Drag** while in relaxed orientation with either hand will move the caret to the left or right on the same line, and moving on Y jumps the caret to the line above or below progressively, where each line jump is mapped to a small Y distance interval.

**Secondary-Pinch-Hold-Drag** while in supinated orientation with either hand will move the caret and highlight any text between current caret and caret start, just like holding SHIFT and pressing left arrow or right arrow. In fact, durin this drag action, the SHIFT badge should render above the UI, and then hide again one release. Y motion will jump the caret up or down to highlight all characters on the line above or below between caret current and caret start, just like holding SHIFT and pressing the Up or Down arrow. 

**Secondary-Pinch-Hold-Drag** while in pronated orientation with either hand will move the caret to the beginning of each word progressively with a default total travel distance on X of 5" mapped to the total width of the active receiver viewport. This is equivalent to holding CTRL and using arrow keys to jump to front of each word. The CTRL badge should render above the UI during this drag and hide again on release.

**Secondary-Pinch-Hold-Drag** while in overflow orientation (palm forward) with either hand will jump the caret to the beginning of new words and highlight every character between caret current and caret start, just like holding SHIFT+CTRL and using arrow keys. The SHIFT and CTRL badges should both render above the UI during drag and hide again on release. This action maps on both X and Y as in other cases.

If the user drags the caret to the middle of a word and then activates **Word Mode**, Lexting will jump the caret to the end of that word to insert a new word after it. This is true when the caret has no highlight. If the caret is highlighting multiple characters when Word Mode activates, Lexting will delete the highlighted portion and prefix a space before the new word if one does not already exist.

By default, the **Back-Word gesture** should delete the entire word the caret currently marks no matter which character position it holds in that word. The only exception is when the caret is located at ahead of the first letter of a word, it is not technically marking that word. It is marking the word-plus-space immediately prior. Activating back-word from that position should delete the prior word and space, not the word forward of the caret. The back-word target changes forward as soon as the caret moves at least one character forward into that new word. 

To backspace-remove a single character, the user should touch middle finger tip to middle finger tip.



</details>
</blockquote>

</details>

<hr style="border: 1px solid gray;">

<a id="repository-layout"></a>
<a id="project-layout"></a>
<details>
<summary><b>📁 Repository Layout</b></summary>
<hr style="border: 1px solid gray;">

<blockquote>
<details>
<summary><b>📂 Package Folder Tree</b></summary>

The Unity package in [`Lexting_Unity_Plugin/`](Lexting_Unity_Plugin/) is what you add to a host project. In the Editor it appears under **Packages → Lexting Spatial Gesture Text** (folder name follows the package id).

```text
Lexting_Unity_Plugin/
├── package.json              UPM manifest (version, Unity minimum, XR/Input dependencies)
├── README.md                 Short install notes for manifest.json
├── ThirdPartyNotices.md      Licenses for embedded third-party source
├── Runtime/                  Player assemblies and assets
│   ├── Scripts/              Lexting C# (typing UI, dictionary, hotkeys, streaming hooks)
│   │   ├── TwoZoneCube/      Dual-volume controllers, nodes, hand cursors
│   │   ├── LetterCube/       Output manager, word assembly, UI receivers
│   │   ├── Input/            Hand/XR adapters, LextingInputModuleManager
│   │   ├── Hotkeys/          Dual-hand hotkey matrix
│   │   ├── EnglishDictionaries/   Word JSON + LextingDictionary
│   │   ├── Tutorial/         In-scene tutorial helpers
│   │   ├── Streaming/        Windows UDP client (desktop passthrough experiments)
│   │   └── ThirdParty/       SimpleJSON, Surge (Pixelplacement subset)
│   ├── Prefabs/              XRRig, letter cubes, output canvases, widgets
│   ├── Resources/            Runtime-loaded assets (macros, conjugation notes, etc.)
│   ├── ThirdParty/           UniRx, WindowsInput, vendored XR Hands HandVisualizer (XRRig)
│   └── (materials, shaders, fonts, audio, models, …)
├── Editor/                   Inspector editors, Surge editor scripts, define-symbol postprocessor
├── Scenes/
│   └── main_01_twozone.unity Reference scene (+ baked lighting data alongside)
└── Releases/                 Quest demo APK notes; download `tutorial_demo.apk` from GitHub Releases
```

Host projects install **OpenXR / Meta Quest / Input System** (and related XR packages) via **their** `Packages/manifest.json`. Those platform packages are declared as dependencies in the plugin’s `package.json` but are not copied into this tree.

</details>
</blockquote>

---

<blockquote>
<details>
<summary><b>🧩 Core Components</b></summary>

| Shortcut | Class | Role |
|----------|--------|------|
| `Lexting.input` | `SpatialGestureInput` | Consolidates input adapters (OpenXR target); publishes gesture and rotation changes. |
| `Lexting.printer` | `LextingOutputManager` | Receives completed characters/words/commands; updates UI fields or Windows key simulation. |
| `Lexting.controller(right)` | `TwoZoneCubeController` | Per-hand typing **volume** (2×2×2 **nodes**): hover, insert, drag, hotkey interaction. |
| `Lexting.controllers` | `TwoZoneCubeControllers` | Parent of both hands; shared trigger state and bounds. |
| *(per node)* | `TwoZoneTrigger` | One letter **node** in the volume; exposes `currentRightHighlightedLetter` / `currentLeftHighlightedLetter`. |
| `Lexting.assembler` | `CubeWordAssemblyController` | Builds the candidate word from grab/drag data; queries the dictionary. |
| `Lexting.finalizer` | `TwoZoneWordListController` | **Finalization mode**: word choice (left **volume**), punctuation (right **volume**), paging. |
| `Lexting.conjugator` | `LextingConjugationState` | Maps two-hand wrist orientation to conjugation during finalization. |
| *(static)* | `LextingDictionary` | Loads English JSON and provides fast prefix lookup. |
| `Lexting.line(right)` | `CubeDragLineVisualizer` | Line renderer from drag start **node** to current **node** while dragging. |
| *(per hand)* | `HandCursor` | Point cursor offset from the hand; hover sensing without embedding the hand in the UI. |
| `Lexting.rHandMarker` / `lHandMarker` | `HandMarker` | Hand transform references for the rest of the stack. |
| `HeadMarker` | `HeadMarker` | Head transform reference. |
| `Lexting.hotkeys` | `LextingHotkeyManager` | Dual-hand hotkeys (both hands on the same **node**, matching rotation). |

**Pingleton vs singleton:** Some types use a **Pingleton** (property-named singleton) so inheritance is not blocked. **`Lexting`** collects the common entry points.

**UniRx:** Extension methods in `EventUtils` and elsewhere subscribe to events and spawn update loops without boilerplate `OnEnable` / `Update` / coroutines. If lifecycle methods seem “missing,” check UniRx usage ([UniRx](https://github.com/neuecc/UniRx)).

</details>
</blockquote>

---

<blockquote>
<details>
<summary><b>🔀 Data Flow</b></summary>

```mermaid
flowchart LR
  OXR[OpenXR input adapter] --> SGI[SpatialGestureInput]
  SGI --> TZC[TwoZoneCubeController]
  TZC --> TZT[TwoZoneTrigger nodes]
  TZC --> TGS[TwoZoneGrabState]
  TGS --> CWA[CubeWordAssemblyController]
  CWA --> LD[LextingDictionary]
  CWA --> TWL[TwoZoneWordListController]
  TWL --> LOM[LextingOutputManager]
  LOM --> UI[InputField / Text receivers]
  LOM --> WIN[Windows InputSimulator]
```

</details>
</blockquote>

---

<blockquote>
<a id="scenes"></a>
<details>
<summary><b>🎬 Sample Scenes</b></summary>
<hr style="border: 1px solid gray;">

Lexting is designed to be integrated into your scenes via the Setup Wizard (file menu `Lexting->Setup`), but the following scene allows quick testing and comparison because Lexting is already preconfigured here.

| Scene | Notes |
|-------|--------|
| `main_01_twozone.unity` | **Primary** reference scene (package: **`Lexting_Unity_Plugin/Scenes/`**) — dual-volume UI + in-scene Descriptor docs |

</details>
</blockquote>

</details>

<hr style="border: 1px solid gray;">

<a id="getting-started"></a>
<details>
<summary><b>🚀 Getting Started</b></summary>
<hr style="border: 1px solid gray;">

<blockquote>
<details>
<summary><b>📲 Sideload Tutorial Demo</b></summary>
<hr style="border: 1px solid gray;">

Sideload the provided `tutorial_demo.apk` on Meta Quest to try Lexting directly. Find it in `Lexting_Unity_Plugin/Releases/tutorial_demo.apk` or on the repo’s [GitHub Releases](https://github.com/scifiuiguy/Lexting/releases) page.

</details>
</blockquote>

---

<blockquote>
<details>
<summary><b>📦 Install the Unity Package and Build</b></summary>
<hr style="border: 1px solid gray;">

1. Install **Unity 6** LTS or higher and open **`Lexting_Unity/`**.
3. Add **`Lexting_Unity_Plugin`** to **`Packages/manifest.json`** or use the file menu option `Window -> Package Manager -> + Dropdown -> Install package from git URL -> paste "git@github.com:scifiuiguy/Lexting.git"`.
4. **`main_01_twozone`** is the fully wired reference scene displayed in tutorial_demo.apk. It can be found in **Packages → Lexting → Scenes**.
5. Open your own scene with an **XR-ready player rig** (OpenXR + XRI). Create a player rig if you don't have one (see Unity OpenXR documentation).
6. Choose the file menu option **Lexting → Setup Scene** — The Lexting Wizard will configure components (especially the `LextingInputModuleManager`) in your open scene, as long as you have an OpenXR-compliant rig in that scene. If you don't, the wizard will throw warnings of incomplete setup. Compare your configuration to the main_01_twozone scene if in doubt. Lexting components have detailed descriptors to help you along.
7. Add a **`ZoneFieldOutputReceiver`** on each **`InputField`** you wish to type into at runtime.
8. Configure Player, Project, and Build Settings per the target platform's documentation (e.g. use Meta's OpenXR documentation for Quest).
9. **File → Build Settings → Android** (main_01_twozone enabled); build, and sideload or Build And Run if you have a live link to Unity.

</details>
</blockquote>

---

<blockquote>
<details>
<summary><b>🔌 Subscribe to Lexting output in code</b></summary>
<hr style="border: 1px solid gray;">

Call **`this.GetLextingOutput`** (all events) or **`this.Subscribe`** (one event) in **`Awake`** on any `MonoBehaviour` to receive text output from Lexting. Call these Lexting output subscriptions in **`Awake`**, not in `OnEnable`, not in `Start`, and definitely not in `Update`. You do not need to unsubscribe to these. Lexting event objects self-sub and self-unsub during OnEnable and OnDisable in the background. Call once in Awake to activate the entire Sub/Unsub workflow.

If you call `GetLextingOutput` directly, you must declare **every required callback as below**. Pass no-op lambdas (`() => { }`) for events you don't intend to implement immediately. Use this kitchen-sink call only if you intend to implement most/all of the callbacks:

```csharp
void Awake()
{
    this.GetLextingOutput(
        tabCallback: () => { /* TAB happened - DO STUFF HERE */ },
        altTabCallback: () => { /* ALT+TAB happened - etc. */ },
        altShiftTabCallback: () => { },
        enterCallback: () => { },
        deleteCallback: () => { },
        backspaceCallback: () => { },
        backWordCallback: (numCharsRemoved) => { },
        undoCallback: () => { },
        redoCallback: () => { },
        cursorMoveCallback: (direction) => { },
        cursorShiftMoveCallback: (direction, highlightedString) => { },
        cursorShiftWordMoveCallback: 
          (direction, numCharsJustSelected, highlightedString) => { },
        altCallback: (on) => { },
        ctrlCallback: (on) => { },
        shiftCallback: (on) => { },
        capsCallback: (on) => { },
        keyCallback: (key) => { }
    );
}
```

If you prefer to sub to **One event at at time** — use `this.Subscribe` instead:

```csharp
void Awake()
{
    this.Subscribe(Lexting.printer.OnEnter, () => { /* ENTER happened - DO STUFF HERE */ });
}
```

</details>
</blockquote>

</details>

<hr style="border: 1px solid gray;">

<a id="deprecated"></a>
<details>
<summary><b>🗄️ Deprecations</b></summary>
<hr style="border: 1px solid gray;">

* **`ControllerType.ThreeZone`** and scripts under `LetterCube/Deprecated/` — superseded by the two-volume typing widget (`TwoZoneCubeController`).
* **`CubeHandTrackingVisualizer`** — fully commented out; **`HandCursor`** replaces it for two-volume mode.
* **MLAPI streaming** — largely commented; treat as work-in-progress snapshot.
* **Retired `InputMode` values and descriptor stubs** — older experiments remain in the codebase but are unmaintained; new work should follow the [OpenXR-first platform targets](#platform-strategy).
* **`QUEST_*` / Oculus-specific input** — legacy prototype paths; prefer **`OPEN_XR`** and avoid extending these for new features.

Third-party bundles shipped for demos (Holoplay Looking Glass, Pixelplacement Surge, WindowsInput, UniRx, etc.) retain their own licenses inside those folders.

</details>

<hr style="border: 1px solid gray;">

