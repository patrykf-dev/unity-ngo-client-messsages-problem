# NGO late-join NetworkTransform repro

Minimal Unity project that reproduces a Netcode for GameObjects bug: a client that joins while the host is moving a `NetworkTransform` ends up seeing the object in the wrong place.

- Unity 6000.6.10f1
- `com.unity.netcode.gameobjects` 2.14.0
- `com.unity.multiplayer.playmode` 3.0.0
- `com.unity.transport` 6.6.0 (the version NGO resolves)
- Built-in Render Pipeline, no other packages

## Run it in 5 steps

1. Open `game/My project` in Unity 6000.6.10f1 and open `Assets/Repro/Scenes/Boot.unity`.
2. Open `Window > Multiplayer > Multiplayer Play Mode` and enable one extra virtual player.
3. Enter Play Mode. In the main Editor click **Start Host** and wait until the cubes move.
4. In the virtual player click **Start Client**. The client holds back its scene loading for 4 seconds (`ReproBootstrap.ClientLoadDelaySeconds`), so it joins while the host keeps moving the cubes.
5. Compare the cubes in both windows. Then click **Teleport movers in place** on the host: the client view becomes correct.

![Host (left) and client (right) after the client joined with a 4.08 s sync window: the client shows the cubes in different positions than the host. The black line marks Z = 0](docs/host-vs-client.webp)

## Movers config

| Mover | `UseHalfFloatPrecision` | Movement |
| --- | --- | --- |
| A | true | always moving |
| B | false | always moving |
| C | false | moves only for 1.5 s after the server starts synchronizing the client, then stops |
| D | true | still while the client joins, starts moving after the client finished synchronizing (negative control) |

### How the join window is created

The bug needs the client to take a while to load the synchronized scene while the host keeps moving objects. Real projects get that window from big scenes or slow disks. Here the client starts an additive async load of `Game` with `allowSceneActivation = false` before it connects. Unity queues every following async scene load behind that operation, so the `Game` load started by `NetworkSceneManager` waits until the delay is released, 4 seconds after synchronization started. The extra `Game` copy only holds a camera and a light, and the `LoadSceneMode.Single` load done by `NetworkSceneManager` unloads it. The main thread keeps running and keeps receiving network messages the whole time. With `ClientLoadDelaySeconds = 0` the window is about 0.05 s and the bug does not show.
