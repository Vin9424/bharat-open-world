using System;
using System.Collections.Generic;
using BharatOpenWorld.CameraSystem;
using BharatOpenWorld.Core;
using BharatOpenWorld.Environment;
using BharatOpenWorld.Optimization;
using BharatOpenWorld.Player;
using BharatOpenWorld.SaveSystem;
using BharatOpenWorld.UI;
using BharatOpenWorld.Vehicles;

namespace BharatOpenWorld.Tests
{
    public static class Program
    {
        private static int _passed;
        private static int _failed;

        public static int Main()
        {
            Console.WriteLine("=== Bharat Open World — Automated Core Simulation Tests ===");

            Run("Player: Idle stays stationary", TestPlayerIdle);
            Run("Player: Walk, run, sprint speed progression", TestPlayerSpeeds);
            Run("Player: Camera-relative forward at 90 deg yaw", TestPlayerCameraRelative);
            Run("Player: Jump, coyote time, gravity & landing", TestPlayerJumpAndLand);
            Run("Player: Stamina exhaustion hysteresis & regen", TestPlayerStamina);
            Run("Player: Footstep cadence triggers while running", TestPlayerFootsteps);
            Run("Player: Driving state locks on-foot displacement", TestPlayerDrivingLock);

            Run("Camera: Pitch clamp & manual look tracking", TestCameraLookAndClamp);
            Run("Camera: Vehicle chase auto-realigns after idle delay", TestCameraAutoRealign);
            Run("Camera: High-speed FOV boost & collision padding", TestCameraFovAndCollision);

            Run("Vehicle: Forward acceleration, gear shift & RPM", TestVehicleAccelAndGears);
            Run("Vehicle: GTA smart brake-then-reverse transition", TestVehicleSmartReverse);
            Run("Vehicle: Handbrake locks rear & lights brake lamps", TestVehicleHandbrake);
            Run("Vehicle: High-speed steering angle reduction", TestVehicleSpeedSteering);
            Run("Vehicle: Unoccupied vehicle applies parking brake", TestVehicleNoDriver);

            Run("TouchInput: Deadzone, circular clamp & auto-sprint", TestTouchInputMath);
            Run("Terrain: Flat village center, carved river & scenic hills", TestWorldTerrainMath);
            Run("VillageLayout: Deterministic, non-overlapping & road-clear", TestVillageLayout);
            Run("Optimization: Presets, hysteresis & adaptive scaler", TestOptimizationModel);
            Run("SaveSchema: Validation, clamping & null repair", TestSaveDataSchema);

            Console.WriteLine($"\nSummary: {_passed} passed, {_failed} failed.");
            return _failed == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                _passed++;
                Console.WriteLine($"  [PASS] {name}");
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine($"  [FAIL] {name}: {ex.Message}");
            }
        }

        private static void Assert(bool cond, string msg)
        {
            if (!cond) throw new Exception(msg);
        }

        private static void TestPlayerIdle()
        {
            var m = new PlayerLocomotionModel(PlayerLocomotionSettings.Default);
            var outp = m.Step(Vec2.Zero, false, false, true, 0f, 1f / 60f);
            Assert(outp.HorizontalSpeed < 0.01f, $"Expected idle speed ~0, got {outp.HorizontalSpeed}");
            Assert(outp.AnimState == PlayerAnimationState.Idle, $"Expected Idle, got {outp.AnimState}");
        }

        private static void TestPlayerSpeeds()
        {
            var s = PlayerLocomotionSettings.Default;
            var walk = new PlayerLocomotionModel(s);
            PlayerLocomotionOutput wOut = default;
            for (int i = 0; i < 60; i++) wOut = walk.Step(new Vec2(0f, 0.45f), false, false, true, 0f, 1f / 60f);

            var run = new PlayerLocomotionModel(s);
            PlayerLocomotionOutput rOut = default;
            for (int i = 0; i < 60; i++) rOut = run.Step(new Vec2(0f, 1f), false, false, true, 0f, 1f / 60f);

            var sprint = new PlayerLocomotionModel(s);
            PlayerLocomotionOutput spOut = default;
            for (int i = 0; i < 60; i++) spOut = sprint.Step(new Vec2(0f, 1f), true, false, true, 0f, 1f / 60f);

            Assert(wOut.HorizontalSpeed > 1.2f && wOut.HorizontalSpeed < s.RunSpeed, $"Walk speed out of range: {wOut.HorizontalSpeed}");
            Assert(rOut.HorizontalSpeed > wOut.HorizontalSpeed + 2.0f, $"Run should exceed walk: run={rOut.HorizontalSpeed}, walk={wOut.HorizontalSpeed}");
            Assert(spOut.HorizontalSpeed > rOut.HorizontalSpeed + 1.5f, $"Sprint should exceed run: sprint={spOut.HorizontalSpeed}, run={rOut.HorizontalSpeed}");
            Assert(spOut.AnimState == PlayerAnimationState.Sprint, $"Expected Sprint state, got {spOut.AnimState}");
        }

        private static void TestPlayerCameraRelative()
        {
            var m = new PlayerLocomotionModel(PlayerLocomotionSettings.Default);
            PlayerLocomotionOutput o = default;
            for (int i = 0; i < 20; i++) o = m.Step(new Vec2(0f, 1f), false, false, true, 90f, 1f / 60f);
            Assert(o.Displacement.X > 0.02f && MathUtil.Abs(o.Displacement.Z) < 0.01f, $"Expected +X movement at yaw 90, got ({o.Displacement.X}, {o.Displacement.Z})");
        }

        private static void TestPlayerJumpAndLand()
        {
            var m = new PlayerLocomotionModel(PlayerLocomotionSettings.Default);
            // Stand on ground, then step off ledge briefly and trigger coyote jump.
            m.Step(Vec2.Zero, false, false, true, 0f, 1f / 60f);
            m.Step(Vec2.Zero, false, false, false, 0f, 0.05f);
            var jumpOut = m.Step(Vec2.Zero, false, true, false, 0f, 1f / 60f);
            Assert(jumpOut.JumpTriggered, "Expected coyote jump to trigger.");
            Assert(jumpOut.VerticalVelocity > 5f, $"Expected positive jump velocity, got {jumpOut.VerticalVelocity}");
            Assert(jumpOut.AnimState == PlayerAnimationState.Jump, $"Expected Jump anim state, got {jumpOut.AnimState}");

            // Simulate falling until negative velocity, then landing.
            PlayerLocomotionOutput fallOut = default;
            for (int i = 0; i < 40; i++) fallOut = m.Step(Vec2.Zero, false, false, false, 0f, 0.03f);
            Assert(fallOut.AnimState == PlayerAnimationState.Fall, $"Expected Fall state, got {fallOut.AnimState}");

            var landOut = m.Step(Vec2.Zero, false, false, true, 0f, 1f / 60f);
            Assert(landOut.LandTriggered && landOut.ImpactSpeed > 2.2f, $"Expected landing trigger, impact={landOut.ImpactSpeed}");
        }

        private static void TestPlayerStamina()
        {
            var m = new PlayerLocomotionModel(PlayerLocomotionSettings.Default);
            bool sawExhaustedLockout = false;
            float minStamina = 100f;
            for (int i = 0; i < 240; i++)
            {
                var o = m.Step(new Vec2(0f, 1f), true, false, true, 0f, 0.03f);
                if (m.Stamina < minStamina) minStamina = m.Stamina;
                if (minStamina <= 0.1f && !o.IsSprinting && m.Stamina < 24f)
                    sawExhaustedLockout = true;
            }
            Assert(minStamina <= 0.1f, $"Expected stamina to fully deplete, min={minStamina}");
            Assert(sawExhaustedLockout, "Expected stamina exhaustion hysteresis to block sprint below 25% recovery.");
        }

        private static void TestPlayerFootsteps()
        {
            var m = new PlayerLocomotionModel(PlayerLocomotionSettings.Default);
            int steps = 0;
            for (int i = 0; i < 120; i++)
            {
                var o = m.Step(new Vec2(0f, 1f), false, false, true, 0f, 1f / 60f);
                if (o.FootstepTriggered) steps++;
            }
            Assert(steps >= 4, $"Expected at least 4 footsteps in 2s run, got {steps}");
        }

        private static void TestPlayerDrivingLock()
        {
            var m = new PlayerLocomotionModel(PlayerLocomotionSettings.Default);
            m.SetInVehicle(true, 45f);
            var o = m.Step(new Vec2(1f, 1f), true, true, true, 0f, 1f / 60f);
            Assert(o.Displacement.Magnitude < 0.0001f && o.AnimState == PlayerAnimationState.Driving, "Expected driving lock with zero on-foot displacement.");
        }

        private static void TestCameraLookAndClamp()
        {
            var cam = new ThirdPersonCameraModel(ThirdPersonCameraSettings.Default, 0f, 10f);
            var pose = cam.Step(Vec3.Zero, 0f, 0f, new Vec2(100f, -2000f), false, 0.016f);
            Assert(pose.PitchDeg <= ThirdPersonCameraSettings.Default.OnFootMaxPitch + 0.01f, $"Pitch not clamped high: {pose.PitchDeg}");
            Assert(pose.YawDeg > 10f, $"Expected yaw rotation, got {pose.YawDeg}");
        }

        private static void TestCameraAutoRealign()
        {
            var s = ThirdPersonCameraSettings.Default;
            var cam = new ThirdPersonCameraModel(s, 120f, 16f);
            CameraPose pose = default;
            for (int i = 0; i < 120; i++)
                pose = cam.Step(Vec3.Zero, 0f, 14f, Vec2.Zero, true, 0.04f);
            float diff = MathUtil.Abs(MathUtil.DeltaAngleDeg(pose.YawDeg, 0f));
            Assert(diff < 12f, $"Expected vehicle chase cam to realign behind target yaw 0, diff={diff}");
        }

        private static void TestCameraFovAndCollision()
        {
            var cam = new ThirdPersonCameraModel(ThirdPersonCameraSettings.Default, 0f, 14f);
            CameraPose slow = default, fast = default;
            for (int i = 0; i < 40; i++) slow = cam.Step(Vec3.Zero, 0f, 2f, Vec2.Zero, true, 0.03f);
            for (int i = 0; i < 60; i++) fast = cam.Step(Vec3.Zero, 0f, 28f, Vec2.Zero, true, 0.03f);
            Assert(fast.FieldOfView > slow.FieldOfView + 5f, $"Expected speed FOV boost: slow={slow.FieldOfView}, fast={fast.FieldOfView}");
            float pulled = cam.ResolveCollisionDistance(2.0f, 7.0f);
            Assert(pulled < 2.0f && pulled >= ThirdPersonCameraSettings.Default.MinAllowedDistance, $"Invalid collision pullback: {pulled}");
        }

        private static void TestVehicleAccelAndGears()
        {
            var v = new VehicleDrivetrainModel(VehicleDrivetrainSettings.VillageSUV);
            var low = v.Step(1f, 0f, 0f, false, 3f, true, 0.02f);
            var high = v.Step(1f, 0f, 0f, false, 22f, true, 0.02f);
            Assert(low.MotorTorqueNm > 1000f, $"Expected strong low-speed torque, got {low.MotorTorqueNm}");
            Assert(high.CurrentGear > low.CurrentGear, $"Expected upshift at 79 km/h: low={low.CurrentGear}, high={high.CurrentGear}");
            Assert(!low.BrakeLightsOn && !low.ReverseLightsOn, "Brake/reverse lights should be off while accelerating forward.");
        }

        private static void TestVehicleSmartReverse()
        {
            var v = new VehicleDrivetrainModel(VehicleDrivetrainSettings.VillageSUV);
            var braking = v.Step(0f, 1f, 0f, false, 12f, true, 0.02f);
            Assert(braking.BrakeTorqueNm > 3000f && braking.BrakeLightsOn && !braking.ReverseLightsOn, "Expected braking while moving forward.");
            var reversing = v.Step(0f, 1f, 0f, false, -0.5f, true, 0.02f);
            Assert(reversing.MotorTorqueNm < -1000f && reversing.CurrentGear == -1 && reversing.ReverseLightsOn, "Expected reverse gear once stopped.");
        }

        private static void TestVehicleHandbrake()
        {
            var v = new VehicleDrivetrainModel(VehicleDrivetrainSettings.VillageSUV);
            var o = v.Step(1f, 0f, 0f, true, 15f, true, 0.02f);
            Assert(o.RearHandbrakeTorqueNm > 4000f && o.BrakeLightsOn, "Expected handbrake to lock rear wheels and light brake lamps.");
        }

        private static void TestVehicleSpeedSteering()
        {
            var v = new VehicleDrivetrainModel(VehicleDrivetrainSettings.VillageSUV);
            VehicleDrivetrainOutput slow = default, fast = default;
            for (int i = 0; i < 30; i++) slow = v.Step(0f, 0f, 1f, false, 2f, true, 0.02f);
            for (int i = 0; i < 30; i++) fast = v.Step(0f, 0f, 1f, false, 28f, true, 0.02f);
            Assert(slow.SteerAngleDeg > fast.SteerAngleDeg + 8f, $"Expected speed-sensitive steering taper: slow={slow.SteerAngleDeg}, fast={fast.SteerAngleDeg}");
        }

        private static void TestVehicleNoDriver()
        {
            var v = new VehicleDrivetrainModel(VehicleDrivetrainSettings.VillageSUV);
            var o = v.Step(1f, 0f, 1f, false, 5f, false, 0.02f);
            Assert(o.MotorTorqueNm == 0f && o.BrakeTorqueNm > 1000f && o.CurrentGear == 0, "Expected parked brake and zero throttle when unoccupied.");
        }

        private static void TestTouchInputMath()
        {
            Assert(TouchInputMath.ProcessJoystick(new Vec2(5f, 4f), 80f, 0.12f).Magnitude == 0f, "Small offset inside deadzone must be zero.");
            var clamped = TouchInputMath.ProcessJoystick(new Vec2(200f, 200f), 80f, 0.12f);
            Assert(clamped.Magnitude <= 1.001f && TouchInputMath.ShouldAutoSprint(clamped), "Outer stick drag should clamp to 1 and auto-sprint.");
            var look = TouchInputMath.NormalizeLookDelta(new Vec2(100f, 0f), 320f, 1.0f);
            Assert(MathUtil.Abs(look.X - 50f) < 0.01f, $"Expected DPI scaling 160/320=0.5, got {look.X}");
        }

        private static void TestWorldTerrainMath()
        {
            float villageH = WorldTerrainMath.SampleHeight(0f, 0f);
            Assert(MathUtil.Abs(villageH) < 0.2f, $"Village center should be flat, got y={villageH}");
            float riverZ = WorldTerrainMath.GetRiverCenterZ(15f);
            float riverBed = WorldTerrainMath.SampleHeight(15f, riverZ);
            Assert(riverBed < WorldTerrainMath.WaterLevelY - 0.5f, $"River bed should lie under water level: bed={riverBed}, water={WorldTerrainMath.WaterLevelY}");
            Assert(WorldTerrainMath.IsOnBridge(0f, WorldTerrainMath.GetRiverCenterZ(0f)), "Main N-S highway river crossing must be on bridge.");
            float hillH = WorldTerrainMath.SampleHeight(145f, 145f);
            Assert(hillH > 8f, $"Expected surrounding hills > 8m, got {hillH}");
            Assert(WorldTerrainMath.ClassifyBiome(0f, 20f) == BiomeKind.AsphaltRoad, "Main road biome mismatch.");
            Assert(WorldTerrainMath.ClassifyBiome(74f, 26f) == BiomeKind.FarmCrop, "East mustard farm biome mismatch.");
        }

        private static void TestVillageLayout()
        {
            var a = VillageLayoutGenerator.Generate(1947);
            var b = VillageLayoutGenerator.Generate(1947);
            Assert(a.Buildings.Count == b.Buildings.Count && a.Buildings.Count >= 12, $"Unexpected building count: {a.Buildings.Count}");
            Assert(a.Trees.Count >= 100, $"Expected >=100 trees, got {a.Trees.Count}");
            Assert(a.Farms.Count >= 4, $"Expected >=4 farms, got {a.Farms.Count}");
            Assert(Vec3.DistanceXZ(a.PlayerSpawn, a.VehicleSpawn) < 16f, "Hero SUV should spawn close to player for immediate vertical slice play.");

            for (int i = 0; i < a.Buildings.Count; i++)
            {
                var bi = a.Buildings[i];
                float dRoad = WorldTerrainMath.DistanceToMainAsphaltRoad(bi.Position.X, bi.Position.Z);
                Assert(dRoad >= WorldTerrainMath.RoadHalfWidthMain + 2.0f, $"Building {bi.Name} too close to main asphalt road (d={dRoad:F2})");
                for (int j = i + 1; j < a.Buildings.Count; j++)
                {
                    var bj = a.Buildings[j];
                    float dist = Vec3.DistanceXZ(bi.Position, bj.Position);
                    Assert(dist > 6.0f, $"Buildings overlap: {bi.Name} vs {bj.Name} dist={dist:F2}");
                }
            }
        }

        private static void TestOptimizationModel()
        {
            var low = QualityProfile.ForPreset(GraphicsPreset.Low);
            var high = QualityProfile.ForPreset(GraphicsPreset.High);
            Assert(low.RenderScale < high.RenderScale && low.ShadowDistance < high.ShadowDistance, "Low preset should be lighter than High preset.");

            var adaptive = new AdaptivePerformanceModel(GraphicsPreset.Medium);
            // Brief 1-second dip should not thrash preset.
            bool changedShort = false;
            for (int i = 0; i < 20; i++) changedShort |= adaptive.RecordFrameSample(0.05f, true, out _);
            Assert(!changedShort, "Brief FPS dip must not cause instant quality thrash.");

            // Sustained ~18 FPS should downgrade from Medium -> Low.
            bool downgraded = false;
            GraphicsPreset rec = GraphicsPreset.Medium;
            for (int i = 0; i < 90; i++)
            {
                if (adaptive.RecordFrameSample(0.055f, true, out rec)) downgraded = true;
            }
            Assert(downgraded && rec == GraphicsPreset.Low, $"Expected adaptive downgrade to Low, got {rec}");

            // Hysteresis test: chunk stays active between load & unload radius.
            bool stayActive = AdaptivePerformanceModel.ShouldChunkBeActive(new Vec3(175f, 0f, 0f), Vec3.Zero, true, 150f, 190f);
            bool stayInactive = AdaptivePerformanceModel.ShouldChunkBeActive(new Vec3(175f, 0f, 0f), Vec3.Zero, false, 150f, 190f);
            Assert(stayActive && !stayInactive, "Chunk streaming hysteresis failed.");
        }

        private static void TestSaveDataSchema()
        {
            var bad = new GameSaveData
            {
                schemaVersion = 0,
                playerHealth = -50f,
                masterVolume = 9.9f,
                touchSensitivity = 0.01f,
                graphicsPreset = 99,
                timeOfDayHours = 27.5f,
                completedMissionIds = null,
                unlockedVehicleIds = new List<string>()
            };
            var fixedData = GameSaveData.SanitizeAndMigrate(bad);
            Assert(fixedData.schemaVersion == 1, "Schema version migration failed.");
            Assert(fixedData.playerHealth >= 1f && fixedData.masterVolume <= 1f, "Range clamping failed.");
            Assert(fixedData.graphicsPreset == (int)GraphicsPreset.Medium, "Invalid preset fallback failed.");
            Assert(fixedData.timeOfDayHours >= 0f && fixedData.timeOfDayHours < 24f, "Time wrap failed.");
            Assert(fixedData.completedMissionIds != null && fixedData.unlockedVehicleIds.Count > 0, "Null/empty list repair failed.");
        }
    }
}
