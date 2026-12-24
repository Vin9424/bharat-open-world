using System;
using System.Collections.Generic;
using BharatOpenWorld.Core;

namespace BharatOpenWorld.SaveSystem
{
    [Serializable]
    public class GameSaveData
    {
        public const int CurrentSchemaVersion = 1;

        public int schemaVersion = CurrentSchemaVersion;
        public string savedAtUtc = "";
        public float playerX;
        public float playerY;
        public float playerZ;
        public float playerYawDeg;
        public float playerHealth = 100f;
        public bool wasInVehicle;
        public float vehicleX;
        public float vehicleY;
        public float vehicleZ;
        public float vehicleYawDeg;
        public float timeOfDayHours = 9.5f;
        public int graphicsPreset = (int)GraphicsPreset.Medium;
        public float masterVolume = 0.85f;
        public float touchSensitivity = 1.0f;
        public float uiScale = 1.0f;
        public bool autoQualityEnabled = true;
        public int currencyRupees = 500;
        public List<string> completedMissionIds = new List<string>();
        public List<string> unlockedVehicleIds = new List<string> { "VillageSUV" };

        public static GameSaveData CreateDefault()
        {
            return new GameSaveData
            {
                schemaVersion = CurrentSchemaVersion,
                savedAtUtc = DateTime.UtcNow.ToString("o"),
                playerX = -7.2f,
                playerY = 0.05f,
                playerZ = -10.5f,
                playerYawDeg = 22f,
                playerHealth = 100f,
                vehicleX = 2.3f,
                vehicleY = 0.6f,
                vehicleZ = -5.5f,
                vehicleYawDeg = 0f,
                timeOfDayHours = 9.5f,
                graphicsPreset = (int)GraphicsPreset.Medium,
                masterVolume = 0.85f,
                touchSensitivity = 1.0f,
                uiScale = 1.0f,
                autoQualityEnabled = true,
                currencyRupees = 500,
                completedMissionIds = new List<string>(),
                unlockedVehicleIds = new List<string> { "VillageSUV" }
            };
        }

        /// <summary>
        /// Validates numeric ranges and migrates older schema versions forward safely.
        /// </summary>
        public static GameSaveData SanitizeAndMigrate(GameSaveData data)
        {
            if (data == null) return CreateDefault();

            if (data.schemaVersion < 1)
                data.schemaVersion = 1;

            data.playerHealth = MathUtil.Clamp(data.playerHealth, 1f, 100f);
            data.masterVolume = MathUtil.Clamp01(data.masterVolume);
            data.touchSensitivity = MathUtil.Clamp(data.touchSensitivity, 0.3f, 2.5f);
            data.uiScale = MathUtil.Clamp(data.uiScale, 0.75f, 1.35f);
            data.timeOfDayHours = ((data.timeOfDayHours % 24f) + 24f) % 24f;
            if (data.graphicsPreset < (int)GraphicsPreset.Low || data.graphicsPreset > (int)GraphicsPreset.High)
                data.graphicsPreset = (int)GraphicsPreset.Medium;
            if (data.completedMissionIds == null)
                data.completedMissionIds = new List<string>();
            if (data.unlockedVehicleIds == null || data.unlockedVehicleIds.Count == 0)
                data.unlockedVehicleIds = new List<string> { "VillageSUV" };

            return data;
        }
    }
}
