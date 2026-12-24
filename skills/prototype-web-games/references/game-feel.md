# Game Feel and Prototype Polish

Do not stop after functional correctness. Perform a deliberate readability, responsiveness, and delight pass without requiring the user to specify every effect.

## Choose an art direction

Define:

- two or three visual-style words;
- a small coherent palette;
- shape and silhouette language;
- typography character;
- background treatment;
- animation character;
- audio mood; and
- one signature effect reinforcing the defining mechanic.

Simple primitives can look intentional when palette, spacing, hierarchy, motion, and feedback are coherent. Use original generated assets when they materially improve identity, but do not spend prototype time producing final marketing art.

## Build a feedback map

For each important event, choose appropriate channels:

- visual state change;
- motion/animation;
- particles or trail;
- camera response;
- sound;
- UI response;
- mobile vibration when appropriate; and
- short timing emphasis such as anticipation, recovery, or a tiny impact pause.

Cover at least:

- primary player action;
- successful interaction or progress;
- damage, invalid action, or mistake;
- progression or score change;
- victory/milestone; and
- failure and restart.

Do not add every effect to every event. Emphasize important state changes and preserve visual hierarchy.

## Readability pass

- Make player-controlled, interactive, dangerous, valuable, and background elements distinguishable.
- Show selection, range, target, cooldown, HP, score, objective, or other state only when relevant.
- Use consistent colors for the same meanings.
- Keep UI readable without covering play, especially on mobile.
- Explain causes: the player should know why an action succeeded, failed, caused damage, or changed progress.

## Responsiveness pass

- Remove avoidable input delay.
- Give controls immediate pressed/selected feedback.
- Tune acceleration, movement, snapping, drag thresholds, aiming, and camera motion for the genre.
- Animate counters and state transitions rather than teleporting every value.
- Keep restart fast.
- Use easing intentionally; avoid slow decorative animation that delays the next decision.

## Delight pass

Add a small number of signature effects such as:

- hit flash, recoil, knockback, trail, muzzle flash, or impact particles for action games;
- tile lift, snap, merge, glow, shake, streak escalation, or satisfying number transformation for puzzles;
- path/range preview, projectile choreography, HP animation, destruction, and turn transition for strategy or board games; and
- a concise celebration for major progress or victory.

Use sound variation so repeated actions do not become identical and tiring. Provide a simple mute control in the prototype when audio is present.

## Reusable juice systems

Reuse or build small configuration-driven helpers for particles, tweening/easing, screen shake, hit flashes, floating text, trails, impact pauses, sound playback, button states, and victory/failure transitions. Keep game rules independent of these effects.

## Restraint and performance

- Do not use shake, flashing, particles, or floating text when they hide critical information.
- Keep effects stable on the supported mobile viewport.
- Avoid creating garbage or unbounded particles in hot loops.
- Respect reduced-motion preferences when practical and avoid severe flashing.
- Treat persistent frame drops, audio overlap, or input obstruction as failed polish.

## Polish completion gate

Pass only when every critical action has clear feedback, success and failure feel different, the game has a coherent identity, the defining mechanic has a signature presentation moment, and the post-polish playtest confirms the effects improve rather than obscure play.
