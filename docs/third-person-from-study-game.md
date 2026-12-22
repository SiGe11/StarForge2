# Third-person camera and walking: what we keep from the study game

The author's diploma-defence study game (`/Users/sige/vedes-jatek`, December 2026) is to be deleted.
This page keeps what [backlog 79](backlog.md#79-reuse-the-defence-study-games-third-person-parts) takes from it for
[28](backlog.md#28-third-person-cinematic-view-beta) (the beta third-person view: a camera with no control) and
[29](backlog.md#29-cutscene-walk-a-trooper-drive-a-mauler) (the walking cutscene). It comes from a read-only review on 2026-12-18; nothing
here has been tried in StarForge yet. The code below is the author's own and comes in under this project's own
licence. Copy the idea and adapt it; it uses no third-party asset.

The author's scope (backlog 79):
- Walking and camera only.
- The study game's shooting was judged bad, so there is no enemy cutscene and no third-person game mode.
- A Mauler's shots in a cutscene are the simulation's own, decided by the rules' odds.

## What StarForge already has
- `RTSCamera`:
  - focus, yaw and distance;
  - `Capture()`, `GoTo()`, `Snap()` and `Glide()` save and restore a view;
  - `scripted` and `inputLocked` stop its input;
  - `Shake()`.
  
  It has nothing that follows a unit from behind, and no collision of the camera against the world.
- `SoldierRigView`: the rigged soldier walks with feet matched to its speed (`WalkFeet`, `RunFeet`). It is driven by the simulation (`GameWorld.Cmd*`) and the view only reads it.
- So 28 needs no walker: the camera follows a real `Unit`. For 29, script a real Trooper with `GameWorld.CmdMove` and film it with the same camera. That leaves the rules and the fog untouched.

## Recommended build (small, about 150 lines)
One view-only component, say `FollowCamera`, made from pieces 1 and 2 below:
1. A chase arm with sphere-cast pull-in and an eased pose.
2. Shake taken from `RTSCamera`.
3. Exit through `Capture`/`GoTo`.
4. When the unit dies, hold on the death a few seconds, then glide back.

Piece 4 is only for a fixed establishing shot. Piece 3 is a fallback for a puppet that is not a `Unit`.

Checks for whoever builds it:
- the fog pass at a third-person pitch (one gallery shot);
- an fps pair in that view;
- a trial that the camera returns to the RTS pose on the unit's death and on the exit key.

## 1. Chase camera with obstruction pull-in (`Hanna.cs`, `Follow`)
- **Pivot:** 1.2 m above the followed body.
- **Arm:** wanted position `yaw * (0, 3.4, -10.5)`. A `SphereCast` of radius 0.3 from pivot to wanted shortens it to `hit.distance - 0.2`, never under 1.5 m, so scenery never blocks the view.
- **Easing:** position and look target are eased apart, with `1 - exp(-dt*k)`, k = 10 for position and 6 for look.
- **Look target:** the aim point, or else 40 m ahead.
- **Shake:** added as `insideUnitSphere * shake * 0.3`.

Fitting it to StarForge:
- **Component:** a `LateUpdate` component beside `RTSCamera`. It sets the camera while `RTSCamera.scripted`/`inputLocked` is on, and reads the `Unit`'s position and heading but never writes them.
- **Replacements:** `Combat.Solid` becomes our terrain, structure and tree layer mask; `field.ShakeNow` becomes the `RTSCamera` shake value.
- **Pivot heights:** keep a small table per type (Trooper about 1.6 m, Mauler 2.5 m).
- **Fog:** the camera sits behind our own unit, but a 10 m arm can show ground beyond its sight. The existing screen-space fog pass must still read at that pitch.
- **Statics:** none. Keep the state in the component and destroy it at match end.

```csharp
void Follow(Transform cam, float dt)
{
    var yaw = Quaternion.Euler(0, aimYaw, 0);
    var pivot = ring.position + Vector3.up * 1.2f;
    var want = pivot + yaw * new Vector3(0, 3.4f, -10.5f);
    var dir = want - pivot;
    if (Physics.SphereCast(pivot, 0.3f, dir.normalized, out var h, dir.magnitude, Combat.Solid, QueryTriggerInteraction.Ignore))
        want = pivot + dir.normalized * Mathf.Max(1.5f, h.distance - 0.2f);
    camPos = Vector3.Lerp(camPos, want, 1f - Mathf.Exp(-dt * 10f));
    var look = markOk ? markAt : ring.position + yaw * new Vector3(0, 0, 40f);
    lookAt = Vector3.Lerp(lookAt, look, 1f - Mathf.Exp(-dt * 6f));
    float s = field.ShakeNow;
    cam.position = camPos + Random.insideUnitSphere * s * 0.3f;
    cam.rotation = Quaternion.LookRotation(lookAt + Vector3.up * 2f - cam.position);
}
```

## 2. Leave, watch the body, come back (`PlayerLife.cs`, `Leave`, `Back`, `Watch`)
- **The study game's way:** `Leave` stores the camera's parent and local pose and detaches it; `Back` re-parents it and restores the pose.
- **In StarForge:** do this with `RTSCamera.Capture()` and `GoTo()`/`Snap()`, not re-parenting.
- **What to copy:** only `Watch`'s offset and rates, for the moment the followed unit dies. It is a calm over-the-shoulder hold, about 2-3 s on the wreck, then a glide back.
- **The death:** take it from the `GameWorld.Event`, never from the `Unit`, which is destroyed 1.3 s after death.
- **Statics:** don't copy `PlayerLife`'s statics (`CapeOwned`/`CapeEarned`).

```csharp
void Watch(Transform c, Transform body, float dt)
{
    var want = body.position + Vector3.up * 3.4f - body.forward * 3.2f + body.right * 1.2f;
    c.position = Vector3.Lerp(c.position, want, 1f - Mathf.Exp(-dt * 3f));
    c.rotation = Quaternion.Slerp(c.rotation, Quaternion.LookRotation(body.position + Vector3.up * 0.3f - c.position), 1f - Mathf.Exp(-dt * 5f));
}
```

## 3. Walk a figure to a point (`Wounds.cs`, `Go`; `Friend.cs`, `Move`): fallback only
- **What it does:** a coroutine moves the transform straight toward a point at `speed`, sets y to the ground height, and turns at 360 degrees a second. It plays a gait clip, and walks backwards when dragging, with the dragged man laid `Reach` in front. It can follow a moving goal or stop early, and it pauses with the game.
- **Not for gameplay:** it moves transforms outside the simulation.
- **Only for a puppet that is not a `Unit`:** that puppet then stays out of `GameWorld`. `SoldierRigView.Attach` needs a `Unit`, so a unit-less variant is medium work.
- **Clip guard worth keeping** (`Friend.cs`): `HasState` plus `CrossFadeInFixedTime(0.2)`. StarForge's rig already does the same.

```csharp
// Over the ground in a straight line. Backwards, the walker faces where he came from.
IEnumerator Go(Transform t, Animator a, Vector3 to, float speed, string gait, bool backwards = false,
               Transform dragged = null, Animator draggedAnim = null, System.Func<bool> stop = null,
               System.Func<Vector3> follow = null)
{
    if (t == null) yield break;
    Play(a, gait, gait == "DragWalk" || gait == "Drag" ? speed / DragFeet : 1f);
    if (draggedAnim != null) Play(draggedAnim, "WoundedDragged", DraggedPlay);
    while (t != null)
    {
        if (stop != null && stop()) yield break;
        if (follow != null) to = follow();
        if (!Paused)
        {
            var p = t.position;
            var d = new Vector3(to.x - p.x, 0, to.z - p.z);
            if (d.magnitude < 0.3f) break;
            var next = p + Vector3.ClampMagnitude(d, speed * Time.deltaTime);
            next.y = WorldBuilder.GroundAt(next.x, next.z);
            t.position = next;
            var look = Quaternion.LookRotation(backwards ? -d : d);
            t.rotation = Quaternion.RotateTowards(t.rotation, look, 360f * Time.deltaTime);
            if (dragged != null)
            {
                var at = t.position + t.forward * Reach;
                dragged.position = Ground(at);
                dragged.rotation = Quaternion.LookRotation(-t.forward);
            }
        }
        yield return null;
    }
}

void Play(string state)   // Friend.cs: only a state the controller has, cross-faded
{
    if (anim == null || state == pose || !anim.HasState(0, Animator.StringToHash(state))) return;
    pose = state;
    anim.CrossFadeInFixedTime(state, 0.2f);
}
```
Speeds in the study game: unhurried 1.8 m/s (CrouchWalk), hurried 3.3-4 m/s (Run).

## 4. Frame a fixed shot (`PlayerController.cs`, `Frame`): optional
- **What it does:** moves to a stand point and turns to look at a target over N seconds, with smoothstep on the position and slerp on the rotation; pitch is taken from the look target's height.
- **When to use it:** for a free 3D establishing shot that `RTSCamera.Glide` (focus, yaw, distance) cannot frame.
- **What to leave out:** the closing `Physics.SyncTransforms()` is a CharacterController trap and does not apply to a camera.

```csharp
for (float t = 0; t < 1; t += Time.deltaTime / seconds)
{
    float k = Mathf.SmoothStep(0, 1, t);
    transform.position = Vector3.Lerp(from, to, k);
    transform.rotation = Quaternion.Slerp(r0, r1, k);   // r1 = LookRotation(look - to), flat
    pitch = Mathf.Lerp(p0, p1, k);                        // p1 = -atan2(look.y - eye.y, flat distance)
    yield return null;
}
```

## Left out, and why
- **The first-person walker** (`PlayerController.Update`, a CharacterController with crouch, sprint and jump): 28 has no control and 29 is scripted.
- **All shooting, driving and aiming** (`Hanna.cs` `Predict`/`Cannon`/`Lance`/`MachineGun`, free hits): hits here go by the rules' odds.
- **`PlayerLife`'s damage and ring-in-the-ears effect:** StarForge has its own wound rules. The tinnitus and desaturation hit effect was a possible idea for a Mauler cutscene, but it was set aside.
- **`Wounds`, `Friend`, `Ally`, `Air`, `MechUnit`:** stand-ins for StarForge's own rules and units.
- **`Atmosphere`:** that camp's night ambience.
- **`RigRest`, `Ragdoll`, `Cape`, `Fell`, `Charring`:** copies of StarForge's own code.
