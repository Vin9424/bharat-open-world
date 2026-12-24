using System.Collections.Generic;
using BharatOpenWorld.CameraSystem;
using BharatOpenWorld.Core;
using BharatOpenWorld.Player;
using UnityEngine;

namespace BharatOpenWorld.Vehicles
{
    /// <summary>
    /// Coordinates smooth player entry/exit between nearby vehicles, camera target switching,
    /// and HUD/control mode transitions.
    /// </summary>
    public class VehicleInteraction
    {
        private readonly PlayerController _player;
        private readonly ThirdPersonCameraController _camera;
        private readonly List<VehicleController> _vehicles = new List<VehicleController>();
        private VehicleController _activeVehicle;
        private VehicleController _nearbyVehicle;

        public VehicleController ActiveVehicle => _activeVehicle;
        public VehicleController NearbyVehicle => _nearbyVehicle;
        public bool IsInVehicle => _activeVehicle != null;

        public VehicleInteraction(PlayerController player, ThirdPersonCameraController camera)
        {
            _player = player;
            _camera = camera;
        }

        public void RegisterVehicle(VehicleController vehicle)
        {
            if (vehicle != null && !_vehicles.Contains(vehicle))
                _vehicles.Add(vehicle);
        }

        public void RefreshProximityPrompt()
        {
            if (_activeVehicle != null || _player == null)
            {
                _nearbyVehicle = null;
                return;
            }

            VehicleController best = null;
            float bestDist = float.MaxValue;
            Vector3 pPos = _player.transform.position;

            for (int i = 0; i < _vehicles.Count; i++)
            {
                var v = _vehicles[i];
                if (v == null) continue;
                float d = Vector3.Distance(pPos, v.transform.position);
                if (d <= v.EnterRadius && d < bestDist)
                {
                    bestDist = d;
                    best = v;
                }
            }
            _nearbyVehicle = best;
        }

        public ControlMode HandleEnterExitRequest(ControlMode currentMode)
        {
            if (_activeVehicle != null)
            {
                ExitActiveVehicle();
                return ControlMode.OnFoot;
            }

            RefreshProximityPrompt();
            if (_nearbyVehicle != null)
            {
                EnterVehicle(_nearbyVehicle);
                return ControlMode.InVehicle;
            }

            return currentMode;
        }

        public void EnterVehicle(VehicleController vehicle)
        {
            if (vehicle == null || _player == null) return;
            _activeVehicle = vehicle;
            _nearbyVehicle = null;
            _player.SetInVehicle(true, vehicle.DriverSeat, vehicle.transform.eulerAngles.y);
            vehicle.SetHasDriver(true);
            _camera?.SetTarget(vehicle.transform, true, false);
        }

        public void ExitActiveVehicle()
        {
            if (_activeVehicle == null || _player == null) return;
            Vector3 exitPos = _activeVehicle.FindSafeExitPosition();
            float exitYaw = _activeVehicle.transform.eulerAngles.y;

            _activeVehicle.SetHasDriver(false);
            _activeVehicle = null;

            _player.SetInVehicle(false, null, exitYaw);
            _player.TeleportTo(exitPos, exitYaw);
            _camera?.SetTarget(_player.transform, false, false);
        }
    }
}
