using BharatOpenWorld.Core;
using BharatOpenWorld.Player;
using BharatOpenWorld.Vehicles;
using UnityEngine;

namespace BharatOpenWorld.Core
{
    /// <summary>
    /// Constructs playable articulated third-person Player and WheelCollider-based Indian Village SUV
    /// with PBR materials, glass, headlights/brake lights, steering wheel, and synthesized audio.
    /// </summary>
    public static class EntityBuilder
    {
        public static PlayerController BuildPlayer(MaterialLibrary mats, Vector3 spawnPos, float yawDeg, RuntimeAnimatorController animatorController = null)
        {
            var root = new GameObject("Player_Hero");
            root.transform.SetPositionAndRotation(spawnPos, Quaternion.Euler(0f, yawDeg, 0f));
            root.layer = GameConstants.PlayerLayer;
            root.tag = GameConstants.PlayerTag;

            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.80f;
            cc.radius = 0.34f;
            cc.center = new Vector3(0f, 0.90f, 0f);

            var visualRoot = new GameObject("VisualRig").transform;
            visualRoot.SetParent(root.transform, false);

            var skinMat = mats.GetOrCreateLit("Mat_PlayerSkin", new Color(0.62f, 0.42f, 0.28f), 0.18f);
            var shirtMat = mats.GetOrCreateLit("Mat_PlayerShirt", new Color(0.85f, 0.36f, 0.18f), 0.12f); // Warm saffron-rust casual shirt
            var jeansMat = mats.GetOrCreateLit("Mat_PlayerJeans", new Color(0.16f, 0.24f, 0.38f), 0.1f);
            var shoeMat = _ShoeMat(mats);
            var hairMat = mats.GetOrCreateLit("Mat_PlayerHair", new Color(0.08f, 0.07f, 0.06f), 0.25f);

            var torsoPivot = new GameObject("TorsoPivot").transform;
            torsoPivot.SetParent(visualRoot, false);
            torsoPivot.localPosition = new Vector3(0f, 0.92f, 0f);

            MakePart("Torso", torsoPivot, PrimitiveType.Capsule, new Vector3(0f, 0.24f, 0f), new Vector3(0.42f, 0.34f, 0.26f), shirtMat);
            MakePart("Belt", torsoPivot, PrimitiveType.Cube, new Vector3(0f, -0.02f, 0f), new Vector3(0.36f, 0.08f, 0.23f), shoeMat);

            var headPivot = new GameObject("HeadPivot").transform;
            headPivot.SetParent(torsoPivot, false);
            headPivot.localPosition = new Vector3(0f, 0.56f, 0f);
            MakePart("Head", headPivot, PrimitiveType.Sphere, new Vector3(0f, 0.14f, 0f), new Vector3(0.24f, 0.27f, 0.24f), skinMat);
            MakePart("Hair", headPivot, PrimitiveType.Sphere, new Vector3(0f, 0.19f, -0.02f), new Vector3(0.255f, 0.20f, 0.26f), hairMat);
            // Subtle sunglasses/brow bar facing forward (+Z) so facing direction is unmistakable.
            MakePart("Sunglasses", headPivot, PrimitiveType.Cube, new Vector3(0f, 0.14f, 0.115f), new Vector3(0.19f, 0.045f, 0.04f), hairMat);

            var leftArm = BuildLimbPivot("LeftArmPivot", torsoPivot, new Vector3(-0.26f, 0.44f, 0f), new Vector3(0.13f, 0.28f, 0.13f), shirtMat, skinMat, false);
            var rightArm = BuildLimbPivot("RightArmPivot", torsoPivot, new Vector3(0.26f, 0.44f, 0f), new Vector3(0.13f, 0.28f, 0.13f), shirtMat, skinMat, false);

            var leftLeg = BuildLimbPivot("LeftLegPivot", visualRoot, new Vector3(-0.11f, 0.88f, 0f), new Vector3(0.15f, 0.40f, 0.16f), jeansMat, shoeMat, true);
            var rightLeg = BuildLimbPivot("RightLegPivot", visualRoot, new Vector3(0.11f, 0.88f, 0f), new Vector3(0.15f, 0.40f, 0.16f), jeansMat, shoeMat, true);

            Animator anim = null;
            if (animatorController != null)
            {
                anim = root.AddComponent<Animator>();
                anim.runtimeAnimatorController = animatorController;
            }

            var visualAnim = root.AddComponent<PlayerVisualAnimator>();
            visualAnim.ConfigureRig(anim, visualRoot, torsoPivot, headPivot, leftArm, rightArm, leftLeg, rightLeg);

            var pc = root.AddComponent<PlayerController>();
            pc.SetVisualAnimator(visualAnim);
            pc.SetAudioClips(
                SimpleAudioSynthesizer.CreateFootstepClip(false),
                SimpleAudioSynthesizer.CreateFootstepClip(true),
                SimpleAudioSynthesizer.CreateLandingClip());

            return pc;
        }

        public static VehicleController BuildVillageSUV(MaterialLibrary mats, Vector3 spawnPos, float yawDeg)
        {
            var root = new GameObject("Vehicle_VillageSUV");
            root.transform.SetPositionAndRotation(spawnPos, Quaternion.Euler(0f, yawDeg, 0f));
            root.layer = GameConstants.VehicleLayer;
            root.tag = GameConstants.VehicleTag;

            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 1480f;

            // Main chassis colliders raised cleanly above WheelCollider ground clearance.
            var bodyCol = root.AddComponent<BoxCollider>();
            bodyCol.center = new Vector3(0f, 0.90f, 0f);
            bodyCol.size = new Vector3(1.90f, 0.82f, 4.35f);

            var cabinCol = root.AddComponent<BoxCollider>();
            cabinCol.center = new Vector3(0f, 1.56f, -0.35f);
            cabinCol.size = new Vector3(1.74f, 0.68f, 2.45f);

            var paintMat = mats.GetOrCreateLit("Mat_SUV_PaintWhite", new Color(0.90f, 0.89f, 0.86f), 0.72f, 0.25f);
            var trimDarkMat = mats.GetOrCreateLit("Mat_SUV_TrimDark", new Color(0.14f, 0.15f, 0.16f), 0.28f, 0.1f);
            var chromeMat = mats.GetOrCreateLit("Mat_SUV_Chrome", new Color(0.82f, 0.84f, 0.86f), 0.88f, 0.92f);
            var glassMat = mats.GetOrCreateLit("Mat_SUV_Glass", new Color(0.10f, 0.18f, 0.24f, 0.76f), 0.92f, 0.22f, null, null, null, true);
            var tireMat = mats.GetOrCreateLit("Mat_SUV_Tire", Color.white, 0.12f, 0f, mats.Textures.TireTreadAlbedo);
            var headLensMat = mats.GetOrCreateLit("Mat_SUV_HeadLens", new Color(0.82f, 0.84f, 0.88f), 0.9f, 0.1f, null, null, null, false, new Color(1f, 0.96f, 0.82f) * 0.2f);
            var brakeLensMat = mats.GetOrCreateLit("Mat_SUV_BrakeLens", new Color(0.45f, 0.05f, 0.05f), 0.65f, 0.05f, null, null, null, false, new Color(0.8f, 0.05f, 0.05f) * 0.1f);
            var revLensMat = mats.GetOrCreateLit("Mat_SUV_RevLens", new Color(0.55f, 0.55f, 0.55f), 0.65f);

            var bodyVisual = new GameObject("BodyVisual").transform;
            bodyVisual.SetParent(root.transform, false);

            // Boxy rugged Indian compact SUV silhouette (inspired by classic rural/highway utility SUVs).
            MakePart("LowerChassis", bodyVisual, PrimitiveType.Cube, new Vector3(0f, 0.76f, 0f), new Vector3(1.88f, 0.58f, 4.30f), paintMat);
            MakePart("SkirtCladding", bodyVisual, PrimitiveType.Cube, new Vector3(0f, 0.48f, 0f), new Vector3(1.94f, 0.22f, 4.38f), trimDarkMat);
            MakePart("Hood", bodyVisual, PrimitiveType.Cube, new Vector3(0f, 1.07f, 1.38f), new Vector3(1.82f, 0.16f, 1.48f), paintMat);
            MakePart("Cabin", bodyVisual, PrimitiveType.Cube, new Vector3(0f, 1.46f, -0.36f), new Vector3(1.76f, 0.82f, 2.58f), paintMat);
            MakePart("Windshield", bodyVisual, PrimitiveType.Cube, new Vector3(0f, 1.44f, 0.94f), new Vector3(1.62f, 0.58f, 0.10f), glassMat).transform.localRotation = Quaternion.Euler(-16f, 0f, 0f);
            MakePart("RearWindow", bodyVisual, PrimitiveType.Cube, new Vector3(0f, 1.46f, -1.66f), new Vector3(1.56f, 0.52f, 0.08f), glassMat);
            MakePart("SideGlassL", bodyVisual, PrimitiveType.Cube, new Vector3(-0.89f, 1.48f, -0.36f), new Vector3(0.06f, 0.48f, 2.24f), glassMat);
            MakePart("SideGlassR", bodyVisual, PrimitiveType.Cube, new Vector3(0.89f, 1.48f, -0.36f), new Vector3(0.06f, 0.48f, 2.24f), glassMat);

            // Roof rack + spare rear wheel (classic Indian highway SUV detail!).
            MakePart("RoofRailL", bodyVisual, PrimitiveType.Cube, new Vector3(-0.70f, 1.93f, -0.4f), new Vector3(0.08f, 0.08f, 1.95f), trimDarkMat);
            MakePart("RoofRailR", bodyVisual, PrimitiveType.Cube, new Vector3(0.70f, 1.93f, -0.4f), new Vector3(0.08f, 0.08f, 1.95f), trimDarkMat);
            var spare = MakePart("RearSpareTire", bodyVisual, PrimitiveType.Cylinder, new Vector3(0f, 1.05f, -2.23f), new Vector3(0.68f, 0.14f, 0.68f), tireMat);
            spare.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            // Front grille & bumpers.
            MakePart("FrontGrille", bodyVisual, PrimitiveType.Cube, new Vector3(0f, 0.86f, 2.16f), new Vector3(1.10f, 0.34f, 0.08f), trimDarkMat);
            MakePart("GrilleChrome", bodyVisual, PrimitiveType.Cube, new Vector3(0f, 0.86f, 2.19f), new Vector3(1.12f, 0.06f, 0.04f), chromeMat);
            MakePart("FrontBumper", bodyVisual, PrimitiveType.Cube, new Vector3(0f, 0.48f, 2.22f), new Vector3(1.94f, 0.24f, 0.18f), trimDarkMat);
            MakePart("RearBumper", bodyVisual, PrimitiveType.Cube, new Vector3(0f, 0.48f, -2.22f), new Vector3(1.94f, 0.24f, 0.18f), trimDarkMat);

            // Number plates (yellow-white Indian style).
            var plateMat = mats.GetOrCreateLit("Mat_PlateWhite", new Color(0.95f, 0.94f, 0.90f), 0.2f);
            MakePart("FrontPlate", bodyVisual, PrimitiveType.Cube, new Vector3(0f, 0.50f, 2.32f), new Vector3(0.52f, 0.13f, 0.03f), plateMat);
            MakePart("RearPlate", bodyVisual, PrimitiveType.Cube, new Vector3(0f, 0.50f, -2.32f), new Vector3(0.52f, 0.13f, 0.03f), plateMat);

            // Headlight, brake, and reverse lens renderers.
            var headL = MakePart("HeadlightL", bodyVisual, PrimitiveType.Cube, new Vector3(-0.68f, 0.88f, 2.16f), new Vector3(0.32f, 0.20f, 0.08f), headLensMat).GetComponent<Renderer>();
            var headR = MakePart("HeadlightR", bodyVisual, PrimitiveType.Cube, new Vector3(0.68f, 0.88f, 2.16f), new Vector3(0.32f, 0.20f, 0.08f), headLensMat).GetComponent<Renderer>();

            var brakeL = MakePart("BrakeLightL", bodyVisual, PrimitiveType.Cube, new Vector3(-0.74f, 0.96f, -2.16f), new Vector3(0.24f, 0.34f, 0.08f), brakeLensMat).GetComponent<Renderer>();
            var brakeR = MakePart("BrakeLightR", bodyVisual, PrimitiveType.Cube, new Vector3(0.74f, 0.96f, -2.16f), new Vector3(0.24f, 0.34f, 0.08f), brakeLensMat).GetComponent<Renderer>();

            var revL = MakePart("RevLightL", bodyVisual, PrimitiveType.Cube, new Vector3(-0.74f, 0.72f, -2.16f), new Vector3(0.22f, 0.12f, 0.08f), revLensMat).GetComponent<Renderer>();
            var revR = MakePart("RevLightR", bodyVisual, PrimitiveType.Cube, new Vector3(0.74f, 0.72f, -2.16f), new Vector3(0.22f, 0.12f, 0.08f), revLensMat).GetComponent<Renderer>();

            var spotL = CreateHeadlightSpot(root.transform, new Vector3(-0.68f, 0.88f, 2.25f));
            var spotR = CreateHeadlightSpot(root.transform, new Vector3(0.68f, 0.88f, 2.25f));

            // Steering wheel & driver seat (right-hand drive India!).
            var steeringWheel = MakePart("SteeringWheel", bodyVisual, PrimitiveType.Cylinder, new Vector3(0.42f, 1.18f, 0.45f), new Vector3(0.34f, 0.04f, 0.34f), trimDarkMat).transform;
            steeringWheel.localRotation = Quaternion.Euler(70f, 0f, 0f);
            var seat = new GameObject("DriverSeat").transform;
            seat.SetParent(root.transform, false);
            seat.localPosition = new Vector3(0.42f, 0.78f, 0.05f);

            // 4 WheelColliders + synced visual wheel meshes.
            var wheelsColRoot = new GameObject("WheelColliders").transform;
            wheelsColRoot.SetParent(root.transform, false);
            var wheelsVisRoot = new GameObject("WheelVisuals").transform;
            wheelsVisRoot.SetParent(root.transform, false);

            var flCol = CreateWheelCollider("WC_FL", wheelsColRoot, new Vector3(-0.92f, 0.42f, 1.38f));
            var frCol = CreateWheelCollider("WC_FR", wheelsColRoot, new Vector3(0.92f, 0.42f, 1.38f));
            var rlCol = CreateWheelCollider("WC_RL", wheelsColRoot, new Vector3(-0.92f, 0.42f, -1.36f));
            var rrCol = CreateWheelCollider("WC_RR", wheelsColRoot, new Vector3(0.92f, 0.42f, -1.36f));

            var flVis = CreateWheelVisual("Wheel_FL", wheelsVisRoot, tireMat, chromeMat);
            var frVis = CreateWheelVisual("Wheel_FR", wheelsVisRoot, tireMat, chromeMat);
            var rlVis = CreateWheelVisual("Wheel_RL", wheelsVisRoot, tireMat, chromeMat);
            var rrVis = CreateWheelVisual("Wheel_RR", wheelsVisRoot, tireMat, chromeMat);

            var vc = root.AddComponent<VehicleController>();
            vc.SetupRuntimeReferences(
                flCol, frCol, rlCol, rrCol,
                flVis, frVis, rlVis, rrVis,
                steeringWheel, seat,
                new[] { spotL, spotR },
                new[] { headL, headR },
                new[] { brakeL, brakeR },
                new[] { revL, revR },
                SimpleAudioSynthesizer.CreateEngineLoopClip(),
                SimpleAudioSynthesizer.CreateHornClip(),
                SimpleAudioSynthesizer.CreateDoorClunkClip());

            return vc;
        }

        private static Material _ShoeMat(MaterialLibrary mats) => mats.GetOrCreateLit("Mat_PlayerShoes", new Color(0.18f, 0.14f, 0.11f), 0.25f);

        private static Transform BuildLimbPivot(string name, Transform parent, Vector3 pivotPos, Vector3 mainScale, Material mainMat, Material tipMat, bool isLeg)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = pivotPos;

            float halfLen = mainScale.y;
            MakePart("Segment", pivot, PrimitiveType.Capsule, new Vector3(0f, -halfLen, 0f), mainScale, mainMat);
            if (isLeg)
            {
                MakePart("Shoe", pivot, PrimitiveType.Cube, new Vector3(0f, -halfLen * 2f - 0.04f, 0.05f), new Vector3(0.13f, 0.09f, 0.24f), tipMat);
            }
            else
            {
                MakePart("Hand", pivot, PrimitiveType.Sphere, new Vector3(0f, -halfLen * 2f + 0.02f, 0f), new Vector3(0.10f, 0.11f, 0.10f), tipMat);
            }
            return pivot;
        }

        private static GameObject MakePart(string name, Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static Light CreateHeadlightSpot(Transform parent, Vector3 localPos)
        {
            var go = new GameObject("HeadlightSpot");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            l.range = 38f;
            l.spotAngle = 56f;
            l.intensity = 5.5f;
            l.color = new Color(1f, 0.94f, 0.80f);
            l.shadows = LightShadows.None; // Keep mobile GPU cheap.
            l.enabled = false;
            return l;
        }

        private static WheelCollider CreateWheelCollider(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var wc = go.AddComponent<WheelCollider>();
            wc.mass = 26f;
            wc.radius = 0.39f;
            wc.suspensionDistance = 0.24f;
            wc.forceAppPointDistance = 0.15f;

            var spring = wc.suspensionSpring;
            spring.spring = 36000f;
            spring.damper = 4600f;
            spring.targetPosition = 0.5f;
            wc.suspensionSpring = spring;

            var fwd = wc.forwardFriction;
            fwd.extremumSlip = 0.35f;
            fwd.extremumValue = 1.25f;
            fwd.asymptoteSlip = 0.8f;
            fwd.asymptoteValue = 0.65f;
            fwd.stiffness = 1.25f;
            wc.forwardFriction = fwd;

            var side = wc.sidewaysFriction;
            side.extremumSlip = 0.25f;
            side.extremumValue = 1.35f;
            side.asymptoteSlip = 0.55f;
            side.asymptoteValue = 0.72f;
            side.stiffness = 1.35f;
            wc.sidewaysFriction = side;

            return wc;
        }

        private static Transform CreateWheelVisual(string name, Transform parent, Material tireMat, Material rimMat)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);

            var tire = MakePart("Tire", root, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.78f, 0.15f, 0.78f), tireMat);
            tire.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var rim = MakePart("Rim", root, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.46f, 0.162f, 0.46f), rimMat);
            rim.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            return root;
        }
    }
}
