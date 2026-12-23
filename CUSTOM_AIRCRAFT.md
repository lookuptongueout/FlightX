# Import a custom aircraft

FlightX 1.8.9 loads up to eight local aircraft. Use models you own or have permission to use. Each import replaces the exterior of a stock aircraft on your computer. The stock template provides the collision shape, cockpit, flight systems, effects and weapon positions. Other players see that template. FlightX never transfers your model to another player.

## Set up your model

1. Create `CarX Drift Racing Online/kino/mods/FlightXAircraft` next to the FlightX folder.
2. Export your exterior as `Falcon.obj`. Apply transforms, orient the nose along +Z and the roof along +Y, and triangulate the mesh. Include UVs if you want to use a texture. FlightX centers the model, aligns the bottom with the template and scales the largest dimension to fit.
3. Optionally add `Falcon.png` as a single texture atlas. Bake your materials into the image. FlightX ignores MTL files, scripts, animations and external paths.
4. Save `Falcon.ini` next to the model. The three files must have the same base name.
5. While out of flight, open **Kino > FlightX > Custom aircraft · Reload models**, then **Choose aircraft**. Select your model under **Custom aircraft**.

### Armed plane

```ini
name=Falcon
type=plane
weapons=armed
template=f16
size=1.00
thrust=1.05
turn=0.95
```

### Utility helicopter

Pair `Scout.obj` with `Scout.ini` and an optional `Scout.png`.

```ini
name=Scout
type=helicopter
weapons=none
template=mh6
size=0.95
thrust=1.00
turn=1.10
```

## Choose a matching template

| Type | Weapons | Template keys |
|---|---|---|
| plane | none | c172, c208, spitfire, c130j, kc135, an12, il76, il78, tu160, tu22, tu95 |
| plane | armed | f15, f16, f22, a10, su27, mig29, su25, su57 |
| plane | bombs | b1, b2 |
| helicopter | none | mh6 |
| helicopter | armed | ah1s, mi24, ah6, ka52 |

Use lower-case template keys. A mismatched type or weapon set prevents loading. The F-35 and flying saucer have special rigs and cannot serve as templates. Choose a template with a similar shape and gear height. The imported exterior is static, including any rotors and wheels modeled into it. In cockpit view FlightX hides the imported mesh for visibility.

The multipliers `size`, `thrust` and `turn` default to 1.00 and accept 0.75 through 1.25. Size affects the local exterior only. Thrust and turn apply only to solo flight. Online play always uses the stock handling and collision profile.

Each OBJ and PNG may be up to 8 MiB. Use up to 100,000 positions, 100,000 UVs, 100,000 triangles and a 2048 × 2048 texture. Use a name of 1–32 characters and an INI of at most 4 KiB. Keep all files directly in FlightXAircraft. Correct any errors shown in Kino and reload.
