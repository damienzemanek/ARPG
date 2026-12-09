arachnidtestsprite — layered rig export from SpriteRig

parts/*.png     One image per bone. Parts behind others (the torso
                behind the arms) are filled in where their occluders
                lie over them, and every part grows a synthesized
                overlap around its joints — so parts can rotate and
                scale away without holes or stumps. Joints are cut
                round, centred on the pivot, so turning one never
                opens a bite: at elbows and wrists the moving part
                carries a complete disc of art and the part behind
                ends in a rounded, filled end (skeleton.json
                jointCaps). Each cut edge is drawn with the
                character's own ink line (skeleton.json cutOutline),
                so a part reads as a finished limb at any angle.
                Without an outline the cut edge is feathered instead.
                handL/handR are the hands (or gloves), children of
                the forearms, so a fist can scale on its own; a
                glove always comes whole on its hand.
skeleton.json   Joints, bone hierarchy, pivots, rest angles (radians
                and degrees), per-part draw order (z), the overlap
                used and each round joint's cap radius. Pixels,
                origin top-left, y down.

Unity: the free SpriteRig Importer builds this rig as a prefab for
you (https://spriterig.com/downloads/spriterig-unity.zip): put it in
your project's Packages folder, unzip this folder into Assets, then
right-click it and pick SpriteRig > Build Rig Prefab.

To rebuild the rig in your engine:
1. Create one node/GameObject per bone, parented as skeleton.json's
   bones[].parent describes (torso and the thighs are roots).
2. For each entry in parts[], attach its PNG to that bone's node,
   offset so the part's pivot sits on the node's origin, and sort
   sprites by the part's z (higher draws in front; where a left
   and a right part share a z, draw the right one in front).
3. Place each node at its bone's headPosition. Rotating a node around
   its origin now bends the character exactly like SpriteRig does.

Tip: seams and cut edges show in proportion to how far a joint turns
from the pose it was cut in. Upload your idle pose opened out so
nothing is hidden: for a boxer, a guard with the arms held wide —
elbows already bent, gloves clear of the face and chest. Every part
is then fully visible and only a small rotation from the real guard.

Re-exporting: a saved rig keeps the joints it was saved with. A fresh
upload or "Re-detect skeleton" uses SpriteRig's current joint
placement, which has improved over time (October 2026: wrists at the
cuff instead of inside the fist, elbows at the arm's crease), so bone
lengths, pivots and rest angles can differ from an earlier export of
the same art. Re-check poses tuned against the old export.

Remember your engine's y-axis: these coordinates are y-down (screen
space); in Unity, negate y and set sprite pivots in pixels.