using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Game.UI;

namespace Game.Utility
{
    public static class EffectPrefabBuilder
    {
        private const string TexturePath = "Assets/_Art/Effect/Particle/p_{0}.png";
        private const string PrefabFolder = "Assets/Resources/World/Effect/";
        private const string UiFolder = "Assets/Resources/UI/Effect/";
        private const int UiLayer = 5;
        private const string AdditivePath = "Assets/_Art/Effect/fx_additive.mat";
        private const string AlphaPath = "Assets/_Art/Effect/fx_particle_alpha.mat";
        private const string SummonSheetPath = "Assets/_Art/Effect/fx_summon_sheet.png";
        private const string SummonMaterialPath = "Assets/_Art/Effect/fx_summon_sheet.mat";
        private const int BaseOrder = 2500;
        private const float Tilt = 0.6f;

        private class Layer
        {
            public string Tex = "glow";
            public bool Add;
            public float Delay;
            public float LifeMin = 0.3f, LifeMax = 0.3f;
            public float SizeMin = 1f, SizeMax = 1f;
            public float Flat = 1f;
            public float Aspect = 1f;
            public Color Color = Color.white;
            public int Count = 1;
            public float Radius;
            public float SpeedMin, SpeedMax;
            public float Up;
            public float RotMin, RotMax;
            public float SizeFrom = 1f, SizeTo = 1f;
            public bool FadeIn;
            public bool Loop;
            public float Alpha = 1f;
            public bool Pulse;
            public Color[] RandomColors;
            public float Spin;
            public float Cone;
            public float PivotY;
            public int SheetColumns, SheetRows;
            public string SheetMaterial;
        }

        [MenuItem("Tools/Effect/Build World Particle Prefabs")]
        public static void BuildAll()
        {
            foreach (var name in new[] { "glow", "ring", "puff", "spark", "slash", "plus", "line", "pillar", "square" })
            {
                SetSprite(string.Format(TexturePath, name));
            }
            EnsureAlphaMaterial();

            var gold = new Color(1f, 0.82f, 0.35f);
            var warm = new Color(1f, 0.95f, 0.8f);
            var cyan = new Color(0.55f, 0.9f, 1f);
            var orange = new Color(1f, 0.55f, 0.18f);
            var green = new Color(0.45f, 1f, 0.5f);
            var red = new Color(1f, 0.3f, 0.25f);

            Save("fx_hit_sword", 0.3f, false, new[]
            {
                new Layer { Tex = "slash", Aspect = 0.5f, LifeMin = 0.2f, LifeMax = 0.2f, SizeMin = 1.5f, SizeMax = 1.5f, RotMin = -40f, RotMax = 40f, SizeFrom = 0.55f, SizeTo = 1f, Color = warm },
                new Layer { Tex = "spark", Count = 3, LifeMin = 0.18f, LifeMax = 0.28f, SizeMin = 0.25f, SizeMax = 0.4f, Radius = 0.15f, SpeedMin = 1.2f, SpeedMax = 2.4f, SizeFrom = 1f, SizeTo = 0f, Color = gold },
            });
            Save("fx_hit_arrow", 0.25f, false, new[]
            {
                new Layer { Tex = "glow", Add = true, LifeMin = 0.1f, LifeMax = 0.1f, SizeMin = 0.7f, SizeMax = 0.7f, SizeFrom = 0.6f, SizeTo = 1f, Color = warm },
                new Layer { Tex = "ring", LifeMin = 0.16f, LifeMax = 0.16f, SizeMin = 0.9f, SizeMax = 0.9f, SizeFrom = 0.2f, SizeTo = 1f, Color = warm, Alpha = 0.9f },
                new Layer { Tex = "line", Count = 5, LifeMin = 0.12f, LifeMax = 0.2f, SizeMin = 0.3f, SizeMax = 0.45f, Aspect = 0.25f, SpeedMin = 2.5f, SpeedMax = 4f, Radius = 0.05f, SizeFrom = 1f, SizeTo = 0.2f, Color = warm },
            });
            Save("fx_hit_magic", 0.4f, false, new[]
            {
                new Layer { Tex = "glow", Add = true, LifeMin = 0.25f, LifeMax = 0.25f, SizeMin = 1.1f, SizeMax = 1.1f, SizeFrom = 0.4f, SizeTo = 1f, Color = cyan },
                new Layer { Tex = "ring", LifeMin = 0.3f, LifeMax = 0.3f, SizeMin = 1.3f, SizeMax = 1.3f, SizeFrom = 0.25f, SizeTo = 1f, Color = cyan },
                new Layer { Tex = "spark", Count = 7, LifeMin = 0.25f, LifeMax = 0.4f, SizeMin = 0.2f, SizeMax = 0.38f, Radius = 0.1f, SpeedMin = 1.5f, SpeedMax = 3.5f, SizeFrom = 1f, SizeTo = 0f, Color = Color.white },
            });
            Save("fx_poof", 0.55f, false, new[]
            {
                new Layer { Tex = "puff", Add = false, Count = 6, LifeMin = 0.3f, LifeMax = 0.5f, SizeMin = 0.45f, SizeMax = 0.7f, Radius = 0.2f, SpeedMin = 0.6f, SpeedMax = 1.6f, SizeFrom = 0.6f, SizeTo = 1.2f, Color = new Color(0.95f, 0.95f, 0.9f), Alpha = 0.85f },
                new Layer { Tex = "spark", Count = 3, LifeMin = 0.2f, LifeMax = 0.35f, SizeMin = 0.2f, SizeMax = 0.32f, Radius = 0.2f, SpeedMin = 1f, SpeedMax = 2.2f, SizeFrom = 1f, SizeTo = 0f, Color = Color.white },
            });
            Save("fx_explosion", 0.8f, false, new[]
            {
                new Layer { Tex = "glow", Add = true, LifeMin = 0.18f, LifeMax = 0.18f, SizeMin = 1.2f, SizeMax = 1.2f, SizeFrom = 0.5f, SizeTo = 1f, Color = new Color(1f, 0.85f, 0.5f) },
                new Layer { Tex = "ring", LifeMin = 0.35f, LifeMax = 0.35f, SizeMin = 1.5f, SizeMax = 1.5f, SizeFrom = 0.3f, SizeTo = 1f, Color = orange },
                new Layer { Tex = "puff", Add = false, Count = 8, LifeMin = 0.4f, LifeMax = 0.65f, SizeMin = 0.45f, SizeMax = 0.75f, Radius = 0.3f, SpeedMin = 0.8f, SpeedMax = 2.2f, SizeFrom = 0.6f, SizeTo = 1.3f, Color = new Color(0.45f, 0.38f, 0.34f), Alpha = 0.8f },
                new Layer { Tex = "spark", Count = 12, LifeMin = 0.3f, LifeMax = 0.55f, SizeMin = 0.2f, SizeMax = 0.4f, Radius = 0.2f, SpeedMin = 2.5f, SpeedMax = 5f, SizeFrom = 1f, SizeTo = 0f, Color = orange },
            });
            Save("fx_merge", 0.7f, false, new[]
            {
                new Layer { Tex = "glow", Add = true, LifeMin = 0.35f, LifeMax = 0.35f, SizeMin = 1.2f, SizeMax = 1.2f, SizeFrom = 0.3f, SizeTo = 1f, Color = gold },
                new Layer { Tex = "ring", Delay = 0.05f, LifeMin = 0.4f, LifeMax = 0.4f, SizeMin = 1.4f, SizeMax = 1.4f, SizeFrom = 0.2f, SizeTo = 1f, Color = gold },
                new Layer { Tex = "spark", Count = 10, LifeMin = 0.35f, LifeMax = 0.6f, SizeMin = 0.22f, SizeMax = 0.4f, Radius = 0.1f, SpeedMin = 1.5f, SpeedMax = 3.5f, SizeFrom = 1f, SizeTo = 0f, Color = gold },
                new Layer { Tex = "spark", LifeMin = 0.4f, LifeMax = 0.4f, SizeMin = 1.2f, SizeMax = 1.2f, SizeFrom = 0.2f, SizeTo = 1f, Color = Color.white },
            });
            Save("fx_heal", 0.9f, false, new[]
            {
                new Layer { Tex = "ring", Flat = Tilt, LifeMin = 0.5f, LifeMax = 0.5f, SizeMin = 1.1f, SizeMax = 1.1f, SizeFrom = 0.4f, SizeTo = 1f, Color = green, Alpha = 0.8f },
                new Layer { Tex = "plus", Count = 4, LifeMin = 0.6f, LifeMax = 0.85f, SizeMin = 0.22f, SizeMax = 0.32f, Radius = 0.35f, Up = 0.9f, SizeFrom = 1f, SizeTo = 0.6f, Color = green },
            });
            Save("fx_telegraph", 0.8f, false, new[]
            {
                new Layer { Tex = "ring", Flat = Tilt, LifeMin = 0.8f, LifeMax = 0.8f, SizeMin = 1f, SizeMax = 1f, Color = red, Pulse = true, Alpha = 0.9f },
                new Layer { Tex = "glow", Flat = Tilt, LifeMin = 0.8f, LifeMax = 0.8f, SizeMin = 1f, SizeMax = 1f, Color = red, Alpha = 0.3f, FadeIn = true },
            });
            Save("fx_skill_burst", 0.7f, false, new[]
            {
                new Layer { Tex = "glow", Add = true, LifeMin = 0.3f, LifeMax = 0.3f, SizeMin = 1.2f, SizeMax = 1.2f, SizeFrom = 0.4f, SizeTo = 1f, Color = gold },
                new Layer { Tex = "spark", LifeMin = 0.35f, LifeMax = 0.35f, SizeMin = 1.6f, SizeMax = 1.6f, SizeFrom = 0.3f, SizeTo = 1f, RotMin = 0f, RotMax = 45f, Color = Color.white },
                new Layer { Tex = "ring", LifeMin = 0.4f, LifeMax = 0.4f, SizeMin = 1.5f, SizeMax = 1.5f, SizeFrom = 0.3f, SizeTo = 1f, Color = orange },
                new Layer { Tex = "spark", Count = 8, LifeMin = 0.35f, LifeMax = 0.55f, SizeMin = 0.2f, SizeMax = 0.35f, Radius = 0.1f, SpeedMin = 2f, SpeedMax = 4.5f, SizeFrom = 1f, SizeTo = 0f, Color = gold },
            });
            Save("fx_skill_aura", 0.9f, false, new[]
            {
                new Layer { Tex = "ring", Flat = Tilt, LifeMin = 0.55f, LifeMax = 0.55f, SizeMin = 1.3f, SizeMax = 1.3f, SizeFrom = 0.3f, SizeTo = 1f, Color = orange },
                new Layer { Tex = "ring", Flat = Tilt, Delay = 0.15f, LifeMin = 0.55f, LifeMax = 0.55f, SizeMin = 1.3f, SizeMax = 1.3f, SizeFrom = 0.3f, SizeTo = 1f, Color = gold, Alpha = 0.8f },
                new Layer { Tex = "spark", Count = 9, LifeMin = 0.5f, LifeMax = 0.8f, SizeMin = 0.18f, SizeMax = 0.3f, Radius = 0.45f, Up = 1.4f, SizeFrom = 1f, SizeTo = 0f, Color = gold },
            });
            Save("fx_core_glow", 1.6f, true, new[]
            {
                new Layer { Tex = "glow", Add = true, LifeMin = 1.6f, LifeMax = 1.6f, SizeMin = 1f, SizeMax = 1f, Color = cyan, Alpha = 0.45f, Pulse = true, Loop = true },
            });
            BuildUi();
            BuildSummon();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        [MenuItem("Tools/Effect/Build Summon Prefab")]
        public static void BuildSummon()
        {
            SetSheet(SummonSheetPath);
            Save("fx_summon", 0.8f, false, new[]
            {
                new Layer { Tex = "summon", SheetColumns = 4, SheetRows = 6, SheetMaterial = SummonMaterialPath, LifeMin = 0.8f, LifeMax = 0.8f, SizeMin = 1.4f, SizeMax = 1.4f, PivotY = 0.36f },
            }, UiFolder, true);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void SetSheet(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }

        private static void BuildUi()
        {
            var gold = new Color(1f, 0.82f, 0.35f);
            var warm = new Color(1f, 0.95f, 0.8f);
            Save("fx_slot_win", 0.55f, false, new[]
            {
                new Layer { Tex = "glow", Add = true, LifeMin = 0.5f, LifeMax = 0.5f, SizeMin = 0.95f, SizeMax = 0.95f, SizeFrom = 0.5f, SizeTo = 1f, Color = gold },
                new Layer { Tex = "spark", Count = 6, LifeMin = 0.3f, LifeMax = 0.5f, SizeMin = 0.08f, SizeMax = 0.14f, Radius = 0.2f, SpeedMin = 0.1f, SpeedMax = 0.25f, SizeFrom = 1f, SizeTo = 0f, Color = Color.white },
            }, UiFolder, true);
            Save("fx_trail", 0.3f, false, new[]
            {
                new Layer { Tex = "glow", Add = true, LifeMin = 0.27f, LifeMax = 0.27f, SizeMin = 1f, SizeMax = 1f, SizeFrom = 1f, SizeTo = 0.25f, Color = gold, Alpha = 0.9f },
            }, UiFolder, true);
            Save("fx_confetti", 1.4f, false, new[]
            {
                new Layer { Tex = "square", Count = 45, LifeMin = 1f, LifeMax = 1.35f, SizeMin = 0.03f, SizeMax = 0.05f, Aspect = 0.6f, Radius = 0.04f, SpeedMin = 0.35f, SpeedMax = 1f, Up = -0.45f, Spin = 360f, SizeFrom = 1f, SizeTo = 0.8f,
                    RandomColors = new[] { new Color(1f, 0.3f, 0.35f), new Color(1f, 0.85f, 0.25f), new Color(0.35f, 0.9f, 0.45f), new Color(0.35f, 0.7f, 1f), new Color(1f, 0.5f, 0.85f) } },
            }, UiFolder, true);
        }

        private static void SetSprite(string path)
        {
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType == TextureImporterType.Sprite)
            {
                return;
            }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.spritePixelsPerUnit = 100f;
            importer.SaveAndReimport();
        }

        private static void EnsureAlphaMaterial()
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(AlphaPath) != null)
            {
                return;
            }
            AssetDatabase.CreateAsset(new Material(Shader.Find("Sprites/Default")), AlphaPath);
        }

        private static void Save(string name, float total, bool loop, Layer[] layerArray, string folder = PrefabFolder, bool isUi = false)
        {
            var root = new GameObject(name);
            var rootSystem = root.AddComponent<ParticleSystem>();
            rootSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var rootMain = rootSystem.main;
            rootMain.duration = total;
            rootMain.loop = loop;
            rootMain.playOnAwake = false;
            rootMain.useUnscaledTime = true;
            rootMain.scalingMode = ParticleSystemScalingMode.Hierarchy;
            rootMain.startLifetime = total;
            rootMain.startSize = 0.01f;
            rootMain.maxParticles = 1;
            rootMain.stopAction = loop ? ParticleSystemStopAction.None : ParticleSystemStopAction.Callback;
            var rootEmission = rootSystem.emission;
            rootEmission.rateOverTime = 0f;
            rootEmission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
            var rootShape = rootSystem.shape;
            rootShape.enabled = false;
            root.GetComponent<ParticleSystemRenderer>().enabled = false;

            var fx = root.AddComponent<ParticleFx>();
            var serialized = new SerializedObject(fx);
            serialized.FindProperty("_particle").objectReferenceValue = rootSystem;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            for(int i = 0; i < layerArray.Length; ++i)
            {
                AddLayer(root.transform, layerArray[i], i, total, isUi ? 0 : BaseOrder);
            }

            if (isUi)
            {
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    t.gameObject.layer = UiLayer;
                }
            }
            var path = folder + name + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static void AddLayer(Transform parent, Layer layer, int index, float total, int baseOrder)
        {
            var go = new GameObject(layer.Tex + index);
            go.transform.SetParent(parent, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.playOnAwake = false;
            main.useUnscaledTime = true;
            main.loop = layer.Loop;
            main.duration = total;
            main.startDelay = layer.Delay;
            main.startLifetime = new ParticleSystem.MinMaxCurve(layer.LifeMin, layer.LifeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(layer.SpeedMin, layer.SpeedMax);
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(layer.SizeMin, layer.SizeMax);
            main.startSizeY = new ParticleSystem.MinMaxCurve(layer.SizeMin * layer.Aspect * layer.Flat, layer.SizeMax * layer.Aspect * layer.Flat);
            main.startSizeZ = 1f;
            main.startRotation = new ParticleSystem.MinMaxCurve(layer.RotMin * Mathf.Deg2Rad, layer.RotMax * Mathf.Deg2Rad);
            main.startColor = new Color(layer.Color.r, layer.Color.g, layer.Color.b, layer.Alpha);
            if (layer.RandomColors != null)
            {
                var keys = new GradientColorKey[layer.RandomColors.Length];
                for(int i = 0; i < keys.Length; ++i)
                {
                    keys[i] = new GradientColorKey(layer.RandomColors[i], keys.Length == 1 ? 0f : i / (float)(keys.Length - 1));
                }
                var random = new Gradient();
                random.SetKeys(keys, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
                main.startColor = new ParticleSystem.MinMaxGradient(random) { mode = ParticleSystemGradientMode.RandomColor };
            }
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = Mathf.Max(8, layer.Count * 4);

            var emission = system.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)layer.Count) });

            var shape = system.shape;
            if (layer.Radius > 0f)
            {
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = layer.Radius;
                shape.radiusThickness = 0f;
            }
            else
            {
                shape.enabled = false;
            }

            if (Mathf.Abs(layer.Up) > 0f)
            {
                var velocity = system.velocityOverLifetime;
                velocity.enabled = true;
                velocity.space = ParticleSystemSimulationSpace.Local;
                velocity.x = 0f;
                velocity.y = layer.Up;
                velocity.z = 0f;
            }

            if (layer.Spin > 0f)
            {
                var rotation = system.rotationOverLifetime;
                rotation.enabled = true;
                rotation.z = new ParticleSystem.MinMaxCurve(-layer.Spin * Mathf.Deg2Rad, layer.Spin * Mathf.Deg2Rad);
            }

            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, layer.SizeFrom), new Keyframe(1f, layer.SizeTo)));

            var color = system.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            if (layer.Pulse)
            {
                gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0.2f, 0f), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0.2f, 1f) });
            }
            else if (layer.FadeIn)
            {
                gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
            }
            else
            {
                gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.35f), new GradientAlphaKey(0f, 1f) });
            }
            color.color = gradient;

            var sheet = system.textureSheetAnimation;
            sheet.enabled = true;
            if (layer.SheetColumns > 0)
            {
                sheet.mode = ParticleSystemAnimationMode.Grid;
                sheet.numTilesX = layer.SheetColumns;
                sheet.numTilesY = layer.SheetRows;
                sheet.animation = ParticleSystemAnimationType.WholeSheet;
                sheet.frameOverTime = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(1f, 1f)));
                size.enabled = false;
                color.enabled = false;
            }
            else
            {
                sheet.mode = ParticleSystemAnimationMode.Sprites;
                sheet.AddSprite(AssetDatabase.LoadAssetAtPath<Sprite>(string.Format(TexturePath, layer.Tex)));
            }

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(layer.SheetMaterial ?? (layer.Add ? AdditivePath : AlphaPath));
            renderer.sortingOrder = baseOrder + index;
            renderer.pivot = new Vector3(0f, layer.PivotY, 0f);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }
}
