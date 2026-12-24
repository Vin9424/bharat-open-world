using UnityEngine;

namespace BharatOpenWorld.Vehicles
{
    /// <summary>
    /// Reusable ScriptableObject preset for cars, SUVs, pickup trucks, jeeps, and motorcycles.
    /// </summary>
    [CreateAssetMenu(fileName = "VehicleConfig", menuName = "Bharat Open World/Vehicle Config")]
    public class VehicleConfig : ScriptableObject
    {
        public string displayName = "Village SUV";
        public VehicleKind kind = VehicleKind.SUV;
        public float massKg = 1480f;
        public Vector3 centerOfMassOffset = new Vector3(0f, -0.48f, 0.08f);
        public float wheelRadius = 0.39f;
        public float suspensionDistance = 0.24f;
        public float suspensionSpring = 36000f;
        public float suspensionDamper = 4600f;
        public float antiRollForce = 7500f;
        public float enterRadiusMeters = 3.4f;
        public Color bodyPaintColor = new Color(0.84f, 0.84f, 0.81f, 1f); // Classic Indian white SUV
        public float hornPitch = 1.0f;

        public VehicleDrivetrainSettings ToDrivetrainSettings()
        {
            return VehicleDrivetrainSettings.CreatePreset(kind);
        }
    }
}
