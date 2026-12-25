// SF_Unit — the lit shader for every unit and structure.
//
// The models are flat-coloured plates; what makes them read as worn machines
// is layered here, from the mesh itself and the ambient occlusion the Blender
// exporter bakes into vertex colour R:
//
//  * panel detail: the original armour photograph, triplanar in object space so
//    it stays glued to a turning unit, as an x2 detail multiply and normal;
//  * edge wear: paint chipped back to bare metal along the bevels, found by
//    screen-space curvature (normals turn fast across a bevel and not at all
//    across a plate; vertex colours cannot tell the two apart, because a
//    plate's corners are the bevel's vertices) and broken up by the detail
//    texture so it reads as chips rather than a stroke;
//  * grime: dust climbing up from the ground and dirt settling in cavities;
//  * rim light: a cool sky rim that keeps silhouettes readable over the ground.
//
// UnitView drives per-unit state on a copy of the material made for that unit
// (a wreck's and the Mech's still go through a property block): _Damage chars
// the surface and, when heavy, opens glowing seams; _BuildLevel shows the
// unbuilt part of a structure above that line as a team-coloured hologram with
// a bright weld line; _Torn (UnitView) is what stays broken: dents, holes torn
// through to a dark inside, and bolted-on parts gone (vertex colour A, View/LooseParts); _Blood is a
// soldier's. _FlashColor is the hit flash; _Burn scorches a dying
// unit or glowing debris. None of it uses discard, which would switch
// off early depth testing on Apple GPUs for every unit using the shader.
//
// Two surfaces glow on their own terms. Crystal (_Crystal) is ore: an eerie,
// breathing light from deep inside the shards -- veins of it seen through the
// surface with parallax, a slow swell and a wave rising through each shard, a
// violet rim -- so a seam reads from across the map. Ore glass (_OreGlowMask) is the window in a Digger's hopper and
// drum; UnitView sets _OreGlow with the load it is carrying, so it is dark until
// the Digger has ore in it.
Shader "StarForge/Unit"
{
    Properties
    {
        _BaseColor("Base colour", Color) = (0.5, 0.5, 0.5, 1)
        _Smoothness("Smoothness", Range(0, 1)) = 0.45
        _Metallic("Metallic", Range(0, 1)) = 0.3
        [HDR] _EmissionColor("Emission", Color) = (0, 0, 0, 1)

        _DetailAlbedoMap("Detail albedo (x2)", 2D) = "linearGrey" {}
        _DetailAlbedoMapScale("Detail albedo strength", Range(0, 2)) = 0.75
        _DetailNormalMap("Detail normal", 2D) = "bump" {}
        _DetailNormalMapScale("Detail normal strength", Range(0, 2)) = 0.6
        _DetailTiling("Detail tiling (repeats per metre)", Float) = 0.5

        _WearColor("Edge wear colour", Color) = (0.62, 0.60, 0.56, 1)
        _WearAmount("Edge wear", Range(0, 1)) = 0.6
        _WearCurvature("Edge wear curvature scale", Float) = 0.05
        _GrimeColor("Grime colour", Color) = (0.16, 0.13, 0.10, 1)
        _GrimeAmount("Grime", Range(0, 1)) = 0.5
        _GrimeHeight("Grime height (m)", Float) = 0.9
        _AOStrength("Baked AO strength", Range(0, 1)) = 0.85
        _RimColor("Rim light", Color) = (0.30, 0.40, 0.55, 1)

        [HideInInspector] _Damage("Damage", Range(0, 1)) = 0
        [HideInInspector] _DamageSeed("Where this unit is marked (xyz), marks per metre (w, 0: char alone)", Vector) = (0, 0, 0, 0)
        [HideInInspector] _Torn("Torn: dents, holes, parts lost; never cools as the char does", Range(0, 1)) = 0
        [HideInInspector] _Wreck("A wreck: how black it burnt, kept while its glow (_Damage) cools", Range(0, 1)) = 0
        [HideInInspector] _Blood("Blood (soldiers)", Range(0, 1)) = 0
        [HideInInspector] _BuildLevel("Construction line, object-space metres", Float) = 100000
        [HideInInspector] _FlashColor("Hit flash", Color) = (0, 0, 0, 0)
        [HideInInspector] _Burn("Burn", Range(0, 1)) = 0
        [HideInInspector] _TeamGlow("Team glow", Color) = (0.1, 0.5, 1, 1)
        [Toggle] _Crystal("Crystal (ore) glow", Float) = 0
        [Toggle] _OreGlowMask("Emission follows the carried load", Float) = 0
        [HideInInspector] _OreGlow("Carried load, 0..1", Range(0, 1)) = 0
        // One material for a whole model: colour G holds the palette slot of each face,
        // and these rows hold what a slot's own material would (SFMaterialLibrary.BuildPalette).
        [Toggle] _UsePalette("Surface from the palette", Float) = 0
        [NoScaleOffset] _PaletteMap("Palette", 2D) = "black" {}
        _NightGlowSlots("Palette slots that glow only at night (first, last)", Vector) = (1000, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half _Smoothness;
            half _Metallic;
            half4 _EmissionColor;
            float4 _DetailAlbedoMap_ST;
            half _DetailAlbedoMapScale;
            half _DetailNormalMapScale;
            float _DetailTiling;
            half4 _WearColor;
            half _WearAmount;
            float _WearCurvature;
            half4 _GrimeColor;
            half _GrimeAmount;
            float _GrimeHeight;
            half _AOStrength;
            half4 _RimColor;
            half _Damage;
            float4 _DamageSeed;
            half _Torn;
            half _Wreck;
            half _Blood;
            float _BuildLevel;
            half4 _FlashColor;
            half _Burn;
            half4 _TeamGlow;
            half _Crystal;
            half _OreGlowMask;
            half _OreGlow;
            half _UsePalette;
            half4 _NightGlowSlots;
        CBUFFER_END
        float _SF_Night;   // a night map's level, 0..1 (FXDirector.Night); 0 by day
        float _SF_Rain;   // how wet a shower has left everything, 0..1 (FXDirector.Weather)
        float _SF_LampsOut;   // the Quenching's lamps out, 0..1 (FXDirector.Night); 0 by day
        // Zero unless -sftune: x added to the paint chips' strength (-1 none), y 1 anchors a skinned
        // mesh's surface to its posed position again (as before the rest channel), z 1 draws
        // RigRestTrials' check (2: its errors alone, black where there are none, for a player's picture,
        // which the grading tints; 3: the heights, with w the ground's world y), w stretches the rest
        // channel in that check (its planted defect).
        float4 _SF_UnitTune;

        // A bolted-on part this unit has lost: vertex colour A holds the damage it goes at (1 on all that stays;
        // SFAssetPostprocessor from View/LooseParts), moved by the unit's own share (LooseParts.LostAt).
        bool SFPartLost(float a)
        {
            if (_DamageSeed.w <= 0.0 || a < 0.02 || a > 0.98) return false;
            a = round(a * 255.0) / 255.0;   // Metal's half colour is a hair off the byte: frac() then parted from the C# side
            return _Torn > a + (frac(a * 13.7 + _DamageSeed.x) - 0.5) * 0.2;
        }
        // Every corner of a lost part on one point off the screen: its triangles have no area, and nothing is discarded.
        #define SF_GONE float4(2.0, 2.0, 2.0, 1.0)
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_DetailAlbedoMap); SAMPLER(sampler_DetailAlbedoMap);
            TEXTURE2D(_DetailNormalMap);
            TEXTURE2D(_PaletteMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                half4  color      : COLOR;
                // A skinned mesh's bind pose (SFAssetPostprocessor.OnPostprocessModel): position with 2 in w, and
                // the normal. A mesh without the channels reads 0 or 1 in w, by the platform.
                float4 restOS     : TEXCOORD1;
                float3 restNormal : TEXCOORD2;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3  normalWS   : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                half3  normalOS   : TEXCOORD3;
                half4  color      : TEXCOORD4;
                half4  fogLight   : TEXCOORD5;   // x fog, yzw vertex lighting
                // Where the plating, the paint chips and the char are anchored: the posed position, or on
                // a skinned mesh its bind pose (w 1), which no limb's swing moves. It stands as the man
                // was bound, whatever he does (a crawling man's boots are at standing height in it), so
                // what goes by height, the view or the clock reads the posed position.
                float4 restOS     : TEXCOORD6;
                half3  restNormal : TEXCOORD7;
            };

            float SFHash3(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float SFNoise3(float3 x)
            {
                float3 i = floor(x);
                float3 f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(SFHash3(i), SFHash3(i + float3(1, 0, 0)), f.x),
                                 lerp(SFHash3(i + float3(0, 1, 0)), SFHash3(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(SFHash3(i + float3(0, 0, 1)), SFHash3(i + float3(1, 0, 1)), f.x),
                                 lerp(SFHash3(i + float3(0, 1, 1)), SFHash3(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            // Hits: one at most in each cell of q, at its own place, struck at its own damage and
            // growing from there, so they come one by one and never move. xyz points from the nearest
            // hit's middle, w is the way to its edge (under 0: inside; 1: none near). A middle keeps
            // to its cell's inner half, so the eight cells round q hold every hit within 0.75; its reach
            // is ended before that, or a big one's soot is cut off straight at a cell's side.
            float4 SFHit(float3 q, half torn)
            {
                float4 best = float4(0, 1, 0, 1);
                float3 base = floor(q - 0.5);
                for (int k = 0; k < 8; k++)
                {
                    float3 c = base + float3(k & 1, (k >> 1) & 1, k >> 2);
                    float a = SFHash3(c);
                    float3 r3 = frac(a * float3(17.3, 43.7, 91.1));
                    // Half the cells are never hit: with a hole in each, a wreck was spotted like a leopard.
                    float u = frac(a * 7.9) * 2.0;
                    float age = torn - u * u;
                    if (u > 1.0 || age <= 0.0) continue;
                    float3 to = q - (c + 0.25 + r3 * 0.5);
                    float l = length(to);
                    float e = l - lerp(0.26, 0.44, saturate(age * 1.6)) * (0.4 + 0.6 * r3.x) + smoothstep(0.55, 0.75, l) * 0.6;
                    if (e < best.w) best = float4(to / max(l, 1e-3), e);
                }
                return best;
            }

            // v out of a rest frame into the posed one, from two steps along the surface in each (ra, rb
            // go to pa, pb, and their normal to its own). Not normalised: |ra x rb|^2 long.
            float3 SFTurnToPose(float3 ra, float3 rb, float3 pa, float3 pb, float3 v)
            {
                float3 rc = cross(ra, rb);
                return pa * dot(cross(rb, rc), v) + pb * dot(cross(rc, ra), v) + cross(pa, pb) * dot(rc, v);
            }

            Varyings Vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = SFPartLost(v.color.a) ? SF_GONE : p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionOS = v.positionOS.xyz;
                o.normalOS = v.normalOS;
                bool rest = v.restOS.w > 1.5 && _SF_UnitTune.y < 0.5;
                o.restOS = rest ? float4(v.restOS.xyz, 1.0) : float4(v.positionOS.xyz, 0.0);
                o.restNormal = rest ? v.restNormal : v.normalOS;
                o.color = v.color;
                o.fogLight.x = ComputeFogFactor(p.positionCS.z);
                o.fogLight.yzw = VertexLighting(p.positionWS, o.normalWS);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 nOS = normalize(i.normalOS);
                // The detail's own frame: the posed one, or a skinned mesh's bind pose. A mesh without
                // the channel reads the interpolants it always did.
                bool atRest = i.restOS.w > 0.5;
                half3 nRest = atRest ? normalize(i.restNormal) : nOS;
                float3 rp = atRest ? i.restOS.xyz : i.positionOS;
                // One pixel's step along the surface, at rest and posed (gradients: outside every branch),
                // brought to about unit length so that nothing below runs out of float.
                float3 ra = ddx(i.restOS.xyz), rb = ddy(i.restOS.xyz);
                float3 pa = ddx(i.positionOS), pb = ddy(i.positionOS);
                float stepScale = 1.0 / max(length(ra) + length(rb), 1e-12);
                ra *= stepScale; rb *= stepScale; pa *= stepScale; pb *= stepScale;
                float3 tp = rp * _DetailTiling;
                half3 w = abs(nRest);
                w *= w; w *= w;
                w /= max(1e-4, w.x + w.y + w.z);

                half3 baseColor = _BaseColor.rgb;
                half3 emissionColor = _EmissionColor.rgb;
                half metallic = _Metallic;
                half smooth = _Smoothness;
                half wearAmount = _WearAmount;
                half grimeAmount = _GrimeAmount;
                half aoStrength = _AOStrength;
                half detailWeight = 1.0;
                if (_UsePalette > 0.5)
                {
                    // A branch, not a keyword: no new shader variants. A slot with no detail
                    // reads as the flat grey an unset detail map would give it.
                    int slot = (int)(i.color.g * 255.0 + 0.5);
                    half4 row0 = LOAD_TEXTURE2D(_PaletteMap, int2(slot, 0));
                    half4 row1 = LOAD_TEXTURE2D(_PaletteMap, int2(slot, 1));
                    half4 row2 = LOAD_TEXTURE2D(_PaletteMap, int2(slot, 2));
                    baseColor = row0.rgb;
                    smooth = row0.a;
                    emissionColor = row1.rgb;
                    // The Quenching: a lamp's bright glow (never a team plate's faint one) goes out with the camps' lamps.
                    emissionColor *= 1.0 - _SF_LampsOut * 0.92 * step(0.7, max(max(emissionColor.r, emissionColor.g), emissionColor.b));
                    // A canopy is dark glass by day and lit from inside at night (the lamps' rule above
                    // read its full glow first, so the Quenching puts it out with them).
                    emissionColor *= lerp(1.0, saturate(_SF_Night), step(_NightGlowSlots.x, slot) * step(slot, _NightGlowSlots.y));
                    metallic = row1.a;
                    wearAmount = row2.r;
                    grimeAmount = row2.g;
                    aoStrength = row2.b;
                    detailWeight = row2.a;
                }

                // Triplanar panel detail in object space.
                // Its alpha is where the plate is struck (scorches, bullet strikes, gouges,
                // cracks: Tools/pack_marks.py), read with the panels at no read of its own.
                half4 detail4 = SAMPLE_TEXTURE2D(_DetailAlbedoMap, sampler_DetailAlbedoMap, tp.zy) * w.x
                              + SAMPLE_TEXTURE2D(_DetailAlbedoMap, sampler_DetailAlbedoMap, tp.xz) * w.y
                              + SAMPLE_TEXTURE2D(_DetailAlbedoMap, sampler_DetailAlbedoMap, tp.xy) * w.z;
                // With the palette the sheet is the plating in red, the chipped paint's field in blue
                // (Tools/pack_surfaces.py); rock, crystal and ore glass bind coloured pictures.
                bool sheet = _UsePalette > 0.5;
                half3 detail = sheet ? detail4.rrr : detail4.rgb;
                half detailLum = lerp(0.5, dot(detail, half3(0.299, 0.587, 0.114)), detailWeight);
                // Normalise the detail multiply by the photograph's own average (its
                // smallest mip), so it adds grain and panelling around the calibrated
                // albedo instead of darkening it: the armour plate photograph averages
                // far below mid-grey, and multiplying by it raw sank every hull.
                half3 detailAvg = SAMPLE_TEXTURE2D_LOD(_DetailAlbedoMap, sampler_DetailAlbedoMap, float2(0.5, 0.5), 12).rgb;
                if (sheet) detailAvg = detailAvg.rrr;
                half3 albedo = baseColor * LerpWhiteTo(detail / max(detailAvg, 0.02), _DetailAlbedoMapScale * detailWeight);

                half normalScale = _DetailNormalMapScale * detailWeight;
                half3 tnX = UnpackNormalScale(SAMPLE_TEXTURE2D(_DetailNormalMap, sampler_DetailAlbedoMap, tp.zy), normalScale);
                half3 tnY = UnpackNormalScale(SAMPLE_TEXTURE2D(_DetailNormalMap, sampler_DetailAlbedoMap, tp.xz), normalScale);
                half3 tnZ = UnpackNormalScale(SAMPLE_TEXTURE2D(_DetailNormalMap, sampler_DetailAlbedoMap, tp.xy), normalScale);
                tnX = half3(tnX.xy + nRest.zy, abs(tnX.z) * nRest.x);
                tnY = half3(tnY.xy + nRest.xz, abs(tnY.z) * nRest.y);
                tnZ = half3(tnZ.xy + nRest.xy, abs(tnZ.z) * nRest.z);
                half3 nDetail = normalize(tnX.zyx * w.x + tnY.xzy * w.y + tnZ.xyz * w.z);
                if (atRest)
                {
                    // The bump (what the plating adds to the rest normal) goes from the bind pose into
                    // the pose by the surface's own turn, and onto the skinned normal. A soldier's parts
                    // hang whole on one bone each, so within a triangle the posed surface is a rigid
                    // image of the rest one and the two pairs of steps give that turn exactly, twist
                    // included (the shortest arc between the two normals lit a groove from a side that
                    // swung with the limb). Cloth on two bones stretches: there the steps' map is only
                    // near a turn, which a bump can bear and the whole normal could not (RigRestTrials:
                    // 0.21 rad off the skinned normal on a celebrant). Steps almost in line (a face seen
                    // edge-on) say nothing: the plain normal there.
                    float3 rc = cross(ra, rb);
                    float rcSq = dot(rc, rc);
                    float3 relief = float3(nDetail) - float3(nRest);
                    float3 bump = SFTurnToPose(ra, rb, pa, pb, relief) / max(rcSq, 1e-8);
                    // Turned, never scaled: where cloth stretches the steps' map lengthens what it turns
                    // (a step twice as long, a bump two to four times as deep). A turn keeps the length.
                    bump *= length(relief) / max(length(bump), 1e-6);
                    nDetail = rcSq > 1e-8 ? half3(normalize(float3(nOS) + bump)) : nOS;
                }
                half3 n = TransformObjectToWorldNormal(nDetail);

                half ao = lerp(1.0, i.color.r, aoStrength);

                // Edge wear on the bevels, kept out of cavities, chipped by the detail texture.
                half curvature = length(fwidth(i.normalWS)) / max(length(fwidth(i.positionWS)), 1e-4);
                half edge = saturate(curvature * _WearCurvature);
                half wear = saturate((edge - 0.35 + (detailLum - 0.45) * 1.4) * 2.5) * wearAmount
                          * smoothstep(0.55, 0.85, i.color.r);
                // Chipped paint (palette only): flakes gone to pale bare steel, most along the edges and in
                // the plating's bright scratches, none in the cavities. Their shapes are the sheet's blue:
                // a field that rises into each flake, so the threshold takes a flake's outline on a
                // flat face and grows it near an edge, and its far mips lie under
                // it (no flakes where they would be sub-pixel and shimmer). Barely metallic,
                // unlike the polished edge wear: as mirror steel the flakes read as bullet holes.
                half chips = 0.0;
                // Only the wing-colour paint chips (the lore's plate: steel-grey iron, chipped colour on
                // it); those slots are the ones with wear and a faint glow of their own. On the grey
                // plate the flakes read as pinholes at the match's camera, whatever their colour.
                half painted = step(0.02, max(max(emissionColor.r, emissionColor.g), emissionColor.b));
                if (sheet && wearAmount > 0.0 && painted > 0.5)
                {
                    chips = smoothstep(0.42, 0.60, detail4.b + edge * 0.30 + (detailLum - 0.5) * 0.5)
                          * wearAmount * smoothstep(0.5, 0.8, i.color.r) * saturate(1.0 + _SF_UnitTune.x);
                    // Paler than the grey paint and barely metallic: in the match, under the sky's dim
                    // reflection, darker or shinier flakes were black pinholes on every hull.
                    albedo = lerp(albedo, _WearColor.rgb * (0.66 + detailLum * 0.3), chips);
                    metallic = lerp(metallic, 0.25, chips);
                    smooth = lerp(smooth, 0.40, chips);
                }
                albedo = lerp(albedo, _WearColor.rgb * (0.7 + detailLum * 0.6), wear);
                metallic = lerp(metallic, 0.85, wear);
                smooth = lerp(smooth, 0.55, wear);
                // Rain: wet plate darkens a little and takes a sheen.
                albedo *= 1.0 - 0.12 * _SF_Rain;
                smooth = lerp(smooth, max(smooth, 0.78), _SF_Rain * 0.7);

                // Dust climbing from the ground, dirt in the cavities.
                half ground = 1.0 - smoothstep(0.0, _GrimeHeight, i.positionOS.y);
                half cavity = saturate((1.0 - i.color.r) * 1.5);
                half grime = saturate((ground * 0.8 + cavity * 0.6) * (0.6 + (0.5 - detailLum) * 1.2)) * grimeAmount * (1.0 - wear);
                albedo = lerp(albedo, _GrimeColor.rgb, grime);
                smooth *= 1.0 - grime * 0.6;

                half3 viewWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half3 emission = emissionColor * (1.0 - max(wear, chips)) * lerp(1.0, _OreGlow, _OreGlowMask) + _FlashColor.rgb;   // bare steel does not glow

                if (_Crystal > 0.5)
                {
                    // Eerie, living crystal. The models carry per-vertex data
                    // (build_models.py): colour G a random value per shard, B the
                    // height along it (0 foot, 1 tip).
                    //  * The light is inside: veins of it sampled deep within the shard,
                    //    along the view ray (two depths of parallax), so they shift
                    //    against the surface as the camera moves and the crystal reads as
                    //    a volume, not a painted shell.
                    //  * The body between the veins is dark, glassy, nearly black teal,
                    //    each flat facet taking its own brightness.
                    //  * A slow breath swells the whole seam every five seconds on its
                    //    own phase (the ground glow in FXDirector keeps time with it),
                    //    and a wave of light climbs each shard; nothing moves faster, so
                    //    at RTS range it reads as breathing, never as flicker.
                    //  * A violet rim at grazing angles, and the tips burn palest.
                    float3 origin = GetObjectToWorldMatrix()._m03_m13_m23;
                    half phase = dot(origin.xz, float2(0.37, 0.23)) * 3.0;
                    half breath = 0.5 + 0.5 * sin(_Time.y * 1.25 + phase);
                    half shard = i.color.g;
                    half along = saturate(i.color.b);
                    half ndv = saturate(dot(n, viewWS));
                    half facet = frac(sin(dot(round(nOS * 8.0), half3(12.9898, 78.233, 37.719))) * 43758.5453);

                    float3 vOS = normalize(TransformWorldToObjectDir(-viewWS));
                    float3 p1 = i.positionOS + vOS * 0.18;
                    float3 p2 = i.positionOS + vOS * 0.42;
                    float drift = _Time.y * 0.06;
                    half v1 = SFNoise3(p1 * 5.0 + float3(0, -drift, shard * 7.0));
                    half v2 = SFNoise3(p2 * 3.1 + float3(shard * 3.0, -drift * 0.7, 0));
                    half veins = pow(saturate(1.0 - abs(v1 - 0.5) * 5.0), 3.0) * 0.8
                               + pow(saturate(1.0 - abs(v2 - 0.5) * 4.0), 3.0) * 0.55;
                    half deep = smoothstep(0.35, 0.8, v2) * 0.35;

                    half rise = frac(along * 0.8 - _Time.y * 0.12 - shard * 3.7 - phase * 0.05);
                    half wave = smoothstep(0.0, 0.12, rise) * (1.0 - smoothstep(0.12, 0.45, rise));

                    half3 core = _EmissionColor.rgb;
                    half peak = max(max(core.r, core.g), core.b);
                    half3 pale = lerp(core, half3(0.75, 1.0, 0.95) * peak, 0.55);
                    // Kept below the level where ACES rolls the teal off to white: the
                    // colour, not the brightness, is what makes it eerie.
                    half inner = (0.06 + 0.18 * facet * facet) + veins * (0.4 + 0.6 * breath) + deep * 0.7
                               + along * along * (0.3 + 0.35 * breath) + wave * 0.5;
                    inner *= lerp(0.45, 1.0, breath);
                    half edgeLight = pow(1.0 - ndv, 2.5);
                    emission = lerp(core, pale, saturate(pow(along, 4.0) * 0.45 + wave * 0.2)) * inner
                             + _RimColor.rgb * edgeLight * (0.5 + 0.5 * breath) + _FlashColor.rgb;
                    albedo = half3(0.004, 0.02, 0.025) + albedo * 0.03;
                    // A little gloss for a glint; more, and the pale sky in every facet
                    // washes the colour out (at 0.5 the tops of the reworked seams read
                    // white from the RTS camera).
                    smooth = 0.38;
                    metallic = 0.0;
                }
                else if (_OreGlowMask > 0.5)
                {
                    // Hauler glass: dark until loaded, then lit from within by the ore,
                    // the light slowly rolling round with the drum and, like the seam it
                    // came from, paler where it is brightest. _OreGlow is eased in and
                    // out by UnitView, flaring past 1 as the hopper seals.
                    half flow = 0.8 + 0.2 * sin(_Time.y * 1.6 + (i.positionOS.x + i.positionOS.y * 1.7) * 4.0);
                    half g = max(_OreGlow, 0.0);
                    half peak = max(max(_EmissionColor.r, _EmissionColor.g), _EmissionColor.b);
                    half3 c = lerp(_EmissionColor.rgb, half3(0.75, 1.0, 0.95) * peak, saturate(g - 0.8));
                    emission = c * g * g * flow + _FlashColor.rgb;
                    albedo *= 1.0 - saturate(g) * 0.8;
                    smooth = 0.6;
                }

                if (_Damage > 0.001 || _Burn > 0.001 || _Torn > 0.001 || _Blood > 0.001)
                {
                    // Damage shows first where the plate's mask says it was struck, and the
                    // broad noise says how far over the hull it has got: by the noise alone
                    // (with a third of the panels' grain) a hurt hull wore smooth black blobs
                    // with a glowing line drawn round each. The mask is the plating texture's
                    // alpha, so only what draws from the palette has one, on every slot of it
                    // (a bullet strikes rubber and glass too, panels or none); rock, crystal
                    // and ore glass carry other detail textures, whose alpha is a scan's
                    // height or nothing, and keep the noise and their own grain as before.
                    bool plated = _UsePalette > 0.5;
                    half struck = plated ? detail4.a : detailLum;
                    // The unit's own places: two hurt tanks are not marked alike (0 on the Mech, as it was).
                    float3 dp = rp + _DamageSeed.xyz;
                    half grow = SFNoise3(dp * 1.9);
                    half nse = plated ? grow * 0.55 + struck * 0.45 : grow * 0.65 + struck * 0.35;
                    half d = saturate(max(_Damage, _Burn));
                    // Where the holes are drawn too, what the fighting chars is soft soot in broad patches: by
                    // the mask, with its hard edge, a hull at half health wore camouflage. What fire chars (more
                    // than is torn: a burnt house has lost little health) and a wreck keep the mask: a
                    // wreck's _Damage cools below its _Torn. A wreck stays as black as it burnt (_Wreck, the
                    // author's card): d alone let it go pale, and held up it would have glowed for good.
                    half burnt = max(d, _Wreck);
                    bool holed = _DamageSeed.w > 0.0;
                    half soften = holed ? 1.0 - saturate(max(max((d - _Torn) * 4.0, (d - 0.75) * 7.0), _Wreck * 8.0)) : 0.0;
                    nse = lerp(nse, grow * 0.85 + struck * 0.15, soften);
                    half charred = smoothstep(1.0 - burnt, 1.0 - burnt + lerp(0.12, 0.45, soften), nse);
                    albedo = lerp(albedo, half3(0.02, 0.018, 0.016), charred * 0.85);
                    smooth *= 1.0 - charred * 0.8;
                    metallic *= 1.0 - charred * 0.5;
                    if (holed)
                    {
                        // Dents: the plate's light pushed about by a slow noise, only in the parts hit and
                        // stronger with the damage. Its slope is taken in the model's frame, not from the
                        // screen's steps (those break into 2 x 2 blocks and swim at the match's camera).
                        float3 q = dp * _DamageSeed.w;
                        half h = SFNoise3(q);
                        half3 slope = half3(SFNoise3(q + float3(0.3, 0, 0)), SFNoise3(q + float3(0, 0.3, 0)), SFNoise3(q + float3(0, 0, 0.3))) - h;
                        slope -= nOS * dot(slope, nOS);
                        half dent = smoothstep(0.05, 0.6, _Torn) * smoothstep(0.38, 0.62, grow);
                        // Holes, hit by hit: a ragged edge, soot round it, a lip of bare steel bent outward, and a
                        // dark inside with a few ribs seen some way behind the plate, so it shifts as the
                        // camera moves. Painted, never clipped. The edge is as wide as a pixel is, or it would
                        // crawl when small. (A slow noise cut at a height, frayed by the plating, drew
                        // camouflage patches instead of holes.)
                        float4 hit = SFHit(q, _Torn);
                        half edge = hit.w + (SFNoise3(q * 4.5) - 0.5) * 0.26 + (0.3 - struck) * 0.05;
                        half soft = min(0.015 + length(fwidth(i.positionWS)) * _DamageSeed.w * 1.2, 0.3);   // edge-on and far it passed 1: steel where nothing struck
                        half hole = 1.0 - smoothstep(-soft, soft, edge);
                        half lip = (1.0 - smoothstep(0.05, 0.05 + soft, edge)) * (1.0 - hole);
                        half soot = 1.0 - smoothstep(0.0, 0.30, edge);
                        half3 away = hit.xyz - nOS * dot(hit.xyz, nOS);
                        nDetail = normalize(nDetail - slope * (3.2 * dent) + away * (lip * 0.9 - soot * (1.0 - lip) * 0.35));
                        n = TransformObjectToWorldNormal(nDetail);
                        albedo = lerp(albedo, half3(0.02, 0.018, 0.016), soot * 0.75);
                        albedo = lerp(albedo, _WearColor.rgb * 0.85, lip * 0.8);
                        metallic = lerp(metallic, 0.6, lip);
                        smooth = lerp(smooth, 0.45, lip);
                        float3 inward = rp + normalize(TransformWorldToObjectDir(-viewWS)) * (0.45 / _DamageSeed.w);
                        half2 rib = smoothstep(0.74, 0.80, frac(inward.xy * _DamageSeed.w * 1.3 + inward.z * 0.7));
                        albedo = lerp(albedo, lerp(half3(0.004, 0.004, 0.004), half3(0.045, 0.04, 0.036), max(rib.x, rib.y)), hole);
                        metallic *= 1.0 - hole;
                        smooth *= 1.0 - hole;
                        ao *= 1.0 - hole * 0.8;
                        emission *= 1.0 - max(hole, soot * 0.7);
                    }
                    if (_Blood > 0.001)
                    {
                        // Dark, soaked in, longer down than across; dull on cloth and a little wet on plate.
                        float3 b = dp * float3(6.0, 3.6, 6.0);
                        half soak = SFNoise3(b) * 0.7 + SFNoise3(b * 2.7) * 0.3 + (struck - 0.3) * 0.12;
                        half wet = smoothstep(0.0, 0.07, soak - lerp(0.71, 0.52, _Blood));
                        albedo = lerp(albedo, half3(0.075, 0.007, 0.005), wet * 0.88);
                        smooth = lerp(smooth, 0.42, wet);
                        metallic *= 1.0 - wet * 0.8;
                    }
                    // Under heavy damage something still smoulders inside a few of the worst
                    // wounds: a dull, slow glow in the heart of a struck place where the damage
                    // has got furthest, and burning units glow all over. (It was a bright line
                    // along the charred patches' outline, pulsing: a rash of orange rings.)
                    // Kept near bloom's threshold of 1 (with a fresh wreck's burn on top the red
                    // reaches about 1.16): a fresh wreck's damage is 0.9 and up to 36 of them
                    // lie about, and a glow well over the threshold made each a yellow lump.
                    half hot = charred * struck * smoothstep(0.62, 0.85, grow) * smoothstep(0.45, 0.8, d);
                    half flicker = 0.75 + 0.25 * sin(_Time.y * 3.1 + i.positionOS.x * 3.0 + i.positionOS.z * 2.3);
                    emission += half3(1.0, 0.30, 0.06) * (hot * flicker * 0.9 + charred * _Burn * _Burn * 2.5);
                }

                if (_BuildLevel < 9999.0)
                {
                    float level = _BuildLevel;
                    half y = i.positionOS.y;
                    half above = smoothstep(level - 0.05, level + 0.05, y);
                    half scan = 0.5 + 0.5 * sin(y * 40.0 - _Time.y * 6.0);
                    half weld = saturate(1.0 - abs(y - level) * 6.0);
                    albedo *= lerp(1.0, 0.2, above);
                    smooth = lerp(smooth, 0.9, above);
                    emission += _TeamGlow.rgb * (above * (0.2 + 0.6 * scan * scan) + weld * 3.0);
                }

                half rim = pow(1.0 - saturate(dot(n, viewWS)), 4.0);
                emission += _RimColor.rgb * rim * 0.35;

                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.positionCS = i.positionCS;
                inputData.normalWS = n;
                inputData.viewDirectionWS = viewWS;
                inputData.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                inputData.fogCoord = InitializeInputDataFog(float4(i.positionWS, 1.0), i.fogLight.x);
                inputData.vertexLighting = i.fogLight.yzw;
                inputData.bakedGI = SampleSH(n);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                SurfaceData s = (SurfaceData)0;
                s.albedo = albedo;
                s.metallic = metallic;
                s.smoothness = smooth;
                s.occlusion = ao;
                s.emission = emission;
                s.normalTS = half3(0, 0, 1);
                s.alpha = 1.0;

                half4 col = UniversalFragmentPBR(inputData, s);
                col.rgb = MixFog(col.rgb, inputData.fogCoord);
                if (_SF_UnitTune.z > 2.5)
                {
                    // RigRestTrials.Heights: the y that the dust from the ground goes by, the real height
                    // over the feet (w = the ground's world y) and the rest channel's y.
                    return half4(i.positionOS.y, i.positionWS.y - _SF_UnitTune.w, rp.y, 1.0);
                }
                if (_SF_UnitTune.z > 0.5)
                {
                    // RigRestTrials: red = how far the rest channel is from a rigid image of the posed
                    // surface (relative, x10), green = the channel is there, blue = how far the rest
                    // normal, turned into the pose, stands from the posed normal (radians, x10; -1 where
                    // the steps said nothing). w plants a known error in both: the rest steps longer by
                    // it, the rest normal turned by it about x.
                    float posed = length(pa) + length(pb);
                    float bind = (length(ra) + length(rb)) * (1.0 + _SF_UnitTune.w);
                    float planted = _SF_UnitTune.w;
                    float3 nr = normalize(i.restNormal);
                    nr = float3(nr.x, nr.y * cos(planted) - nr.z * sin(planted), nr.y * sin(planted) + nr.z * cos(planted));
                    float3 np = SFTurnToPose(ra, rb, pa, pb, nr);
                    float3 nc = cross(ra, rb);
                    float off = dot(nc, nc) > 1e-8 ? length(normalize(np) - normalize(i.normalOS)) * 10.0 : -1.0;
                    bool errorsOnly = _SF_UnitTune.z > 1.5;
                    return half4(saturate(abs(posed - bind) / max(posed, 1e-6) * 10.0),
                                 errorsOnly ? 0.0 : i.restOS.w, errorsOnly ? max(off, 0.0) : off, 1.0);
                }
                return half4(col.rgb, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex UnitShadowVert
            #pragma fragment SFShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "SFPasses.hlsl"
            struct UnitAttributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
            SFShadowVaryings UnitShadowVert(UnitAttributes v)
            {
                SFSimpleAttributes s; s.positionOS = v.positionOS; s.normalOS = v.normalOS;
                SFShadowVaryings o = SFShadowVert(s);
                if (SFPartLost(v.color.a)) o.positionCS = SF_GONE;
                return o;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex UnitDepthVert
            #pragma fragment SFDepthFrag
            #include "SFPasses.hlsl"
            struct UnitAttributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
            SFDepthVaryings UnitDepthVert(UnitAttributes v)
            {
                SFSimpleAttributes s; s.positionOS = v.positionOS; s.normalOS = v.normalOS;
                SFDepthVaryings o = SFDepthVert(s);
                if (SFPartLost(v.color.a)) o.positionCS = SF_GONE;
                return o;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex UnitDepthVert
            #pragma fragment SFDepthNormalsFrag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "SFPasses.hlsl"
            struct UnitAttributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
            SFDepthVaryings UnitDepthVert(UnitAttributes v)
            {
                SFSimpleAttributes s; s.positionOS = v.positionOS; s.normalOS = v.normalOS;
                SFDepthVaryings o = SFDepthVert(s);
                if (SFPartLost(v.color.a)) o.positionCS = SF_GONE;
                return o;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
