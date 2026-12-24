package com.bharatstudio.openworld;

/**
 * Thread-safe gameplay simulation state: third-person player locomotion, OBB building collisions,
 * drivable Village SUV kinematics/suspension/lights/gearbox, orbit/chase camera, and day-night clock.
 */
public final class GameState {
    public static final int MODE_ON_FOOT = 0;
    public static final int MODE_IN_VEHICLE = 1;

    // Input snapshot written by GameHudView (UI thread), read by GL thread.
    public static final class InputState {
        public volatile float joyX, joyY;
        public volatile float lookDeltaX, lookDeltaY;
        public volatile boolean sprintHeld;
        public volatile boolean jumpQueued;
        public volatile boolean enterExitQueued;
        public volatile boolean headlightToggleQueued;

        public volatile boolean steerLeft, steerRight;
        public volatile boolean gasHeld, brakeHeld, handbrakeHeld, hornHeld;

        public synchronized void addLookDelta(float dx, float dy) {
            lookDeltaX += dx;
            lookDeltaY += dy;
        }

        public synchronized float consumeLookX() {
            float v = lookDeltaX;
            lookDeltaX = 0f;
            return v;
        }

        public synchronized float consumeLookY() {
            float v = lookDeltaY;
            lookDeltaY = 0f;
            return v;
        }
    }

    public final VillageLayout layout;
    public final InputState input = new InputState();

    // Modes & stats
    public volatile int mode = MODE_ON_FOOT;
    public volatile boolean paused = false;
    public volatile boolean audioMuted = false;
    public volatile float timeOfDayHours = 9.8f;
    public volatile float fpsSmoothed = 60f;
    public volatile String toastMessage = "";
    public volatile float toastTimer = 0f;

    // Player state
    public float px, py, pz, pYawDeg;
    public float pVx, pVz, pVy;
    public boolean pGrounded = true;
    public float pCoyoteTimer = 0.14f;
    public float pStamina = 1f;
    public boolean pStaminaExhausted = false;
    public float pHealth = 1f;
    public float pSpeed = 0f;
    public boolean pSprinting = false;
    public float pGaitPhase = 0f;
    private float stepDistAccum = 0f;

    // Vehicle (Village SUV) state
    public float vx, vy, vz, vYawDeg;
    public float vSpeedMps = 0f;
    public float vSteerInput = 0f;
    public float vWheelSpinRad = 0f;
    public float vBodyPitchDeg = 0f;
    public float vBodyRollDeg = 0f;
    public float vSuspBob = 0f;
    public int vGear = 0; // -1 R, 0 N, 1..5
    public float vNormRpm = 0f;
    public boolean vHeadlightsOn = false;
    public boolean vBrakeLightsOn = false;
    public boolean vReverseLightsOn = false;
    public boolean vHornActive = false;

    // Camera state
    public float camYawDeg = 20f;
    public float camPitchDeg = 16f;
    public float camDist = 5.4f;
    public float camPivotX, camPivotY, camPivotZ;
    public float camIdleTimer = 0f;
    public float camShake = 0f;

    // Audio event flags consumed by GameAudioEngine
    public volatile boolean eventFootstep = false;
    public volatile boolean eventLand = false;
    public volatile boolean eventDoor = false;

    // HUD snapshots
    public volatile boolean canEnterVehicle = false;

    public GameState(VillageLayout layout) {
        this.layout = layout;
        respawn();
    }

    public void respawn() {
        mode = MODE_ON_FOOT;
        px = layout.playerSpawnX;
        pz = layout.playerSpawnZ;
        py = WorldTerrainMath.sampleSurfaceHeight(px, pz);
        pYawDeg = layout.playerSpawnYawDeg;
        pVx = pVz = pVy = 0f;
        pGrounded = true;
        pStamina = 1f;
        pStaminaExhausted = false;

        vx = layout.vehicleSpawnX;
        vz = layout.vehicleSpawnZ;
        vy = WorldTerrainMath.sampleSurfaceHeight(vx, vz);
        vYawDeg = layout.vehicleSpawnYawDeg;
        vSpeedMps = 0f;
        vSteerInput = 0f;
        vGear = 0;
        vNormRpm = 0f;
        vHeadlightsOn = isNightOrDusk();

        camYawDeg = pYawDeg;
        camPitchDeg = 16f;
        camDist = 5.4f;
        camPivotX = px;
        camPivotY = py + 1.55f;
        camPivotZ = pz;
        camIdleTimer = 2f;
        showToast("Village Ready — Walk or Tap DRIVE!");
    }

    public void setTimePreset(float hours) {
        timeOfDayHours = ((hours % 24f) + 24f) % 24f;
        vHeadlightsOn = isNightOrDusk();
        showToast(String.format(java.util.Locale.US, "Time %02d:%02d", (int) timeOfDayHours, (int) ((timeOfDayHours % 1f) * 60f)));
    }

    public boolean isNightOrDusk() {
        return timeOfDayHours < 6.2f || timeOfDayHours > 18.2f;
    }

    public void showToast(String msg) {
        toastMessage = msg;
        toastTimer = 2.6f;
    }

    public void step(float dt) {
        if (paused) return;
        dt = WorldTerrainMath.clamp(dt, 0.001f, 0.05f);

        timeOfDayHours = (timeOfDayHours + 0.006f * dt) % 24f;
        if (toastTimer > 0f) toastTimer = Math.max(0f, toastTimer - dt);

        // Process camera touch-look (right-handed OpenGL Y-up: dragging right rotates clockwise from above)
        float ldx = input.consumeLookX();
        float ldy = input.consumeLookY();
        if (Math.abs(ldx) > 0.01f || Math.abs(ldy) > 0.01f) {
            camYawDeg = normalizeAngle(camYawDeg - ldx * 0.24f);
            camPitchDeg = WorldTerrainMath.clamp(camPitchDeg + ldy * 0.17f, mode == MODE_IN_VEHICLE ? 2f : -12f, 54f);
            camIdleTimer = 0f;
        } else {
            camIdleTimer += dt;
        }

        // Handle Enter/Exit vehicle toggle
        if (input.enterExitQueued) {
            input.enterExitQueued = false;
            if (mode == MODE_ON_FOOT && isNearVehicle()) {
                mode = MODE_IN_VEHICLE;
                eventDoor = true;
                vHeadlightsOn = vHeadlightsOn || isNightOrDusk();
                camIdleTimer = 2.0f;
                showToast("Driving Village SUV");
            } else if (mode == MODE_IN_VEHICLE) {
                exitVehicle();
            }
        }

        if (input.headlightToggleQueued) {
            input.headlightToggleQueued = false;
            if (mode == MODE_IN_VEHICLE) {
                vHeadlightsOn = !vHeadlightsOn;
                showToast(vHeadlightsOn ? "Headlights ON" : "Headlights OFF");
            }
        }

        if (mode == MODE_ON_FOOT) {
            stepPlayer(dt);
            stepVehicleIdle(dt);
        } else {
            stepVehicleDriven(dt);
            px = vx;
            py = vy + 0.5f;
            pz = vz;
            pYawDeg = vYawDeg;
            pSpeed = 0f;
            pSprinting = false;
        }

        canEnterVehicle = (mode == MODE_ON_FOOT) && isNearVehicle();
        stepCamera(dt);
    }

    private boolean isNearVehicle() {
        return Math.hypot(px - vx, pz - vz) <= 4.1f;
    }

    private void exitVehicle() {
        mode = MODE_ON_FOOT;
        eventDoor = true;
        vHornActive = false;
        float rad = (float) Math.toRadians(vYawDeg);
        // Right-handed OpenGL: forward=(sin,cos), right=cross(fwd,up)=(-cos, sin)
        float rightX = -(float) Math.cos(rad);
        float rightZ = (float) Math.sin(rad);
        // Try left door, then right door, then rear so player never spawns inside a wall.
        float[][] offsets = {
                {-rightX * 2.25f, -rightZ * 2.25f},
                {rightX * 2.25f, rightZ * 2.25f},
                {-(float) Math.sin(rad) * 3.1f, -(float) Math.cos(rad) * 3.1f}
        };
        float exitX = vx + offsets[0][0];
        float exitZ = vz + offsets[0][1];
        for (float[] o : offsets) {
            float tx = vx + o[0];
            float tz = vz + o[1];
            if (!isPointInsideAnyBuilding(tx, tz, 0.5f)) {
                exitX = tx;
                exitZ = tz;
                break;
            }
        }
        px = exitX;
        pz = exitZ;
        py = WorldTerrainMath.sampleSurfaceHeight(px, pz);
        pVx = pVz = pVy = 0f;
        pGrounded = true;
        pYawDeg = vYawDeg;
        showToast("Exited Vehicle");
    }

    private void stepPlayer(float dt) {
        float ix = input.joyX;
        float iy = input.joyY;
        float mag = (float) Math.hypot(ix, iy);
        if (mag > 1f) {
            ix /= mag;
            iy /= mag;
            mag = 1f;
        }

        boolean wantsSprint = (input.sprintHeld || mag > 0.90f) && mag > 0.55f && pGrounded && !pStaminaExhausted;
        if (wantsSprint) {
            pStamina = Math.max(0f, pStamina - 0.17f * dt);
            if (pStamina <= 0.005f) pStaminaExhausted = true;
        } else {
            pStamina = Math.min(1f, pStamina + (mag > 0.1f ? 0.09f : 0.16f) * dt);
            if (pStaminaExhausted && pStamina >= 0.25f) pStaminaExhausted = false;
        }
        pSprinting = wantsSprint;

        float sinC = (float) Math.sin(Math.toRadians(camYawDeg));
        float cosC = (float) Math.cos(Math.toRadians(camYawDeg));
        // Right-handed OpenGL: forward=(sinC, cosC), right=(-cosC, sinC)
        float wx = -ix * cosC + iy * sinC;
        float wz = ix * sinC + iy * cosC;
        float wlen = (float) Math.hypot(wx, wz);
        if (wlen > 1e-4f) {
            wx /= wlen;
            wz /= wlen;
        }

        float targetSpeed = 0f;
        if (mag > 0.1f) {
            if (wantsSprint) targetSpeed = 9.0f;
            else if (mag < 0.55f) targetSpeed = lerp(1.5f, 3.0f, (mag - 0.1f) / 0.45f);
            else targetSpeed = lerp(3.0f, 6.2f, (mag - 0.55f) / 0.45f);
        }

        float tvx = wx * targetSpeed;
        float tvz = wz * targetSpeed;
        float rate = (mag > 0.1f ? 24f : 26f) * (pGrounded ? 1f : 0.35f) * dt;
        pVx = moveTowards(pVx, tvx, rate);
        pVz = moveTowards(pVz, tvz, rate);
        pSpeed = (float) Math.hypot(pVx, pVz);

        if (mag > 0.12f) {
            float targetYaw = (float) Math.toDegrees(Math.atan2(wx, wz));
            pYawDeg = moveTowardsAngle(pYawDeg, targetYaw, 540f * dt);
        }

        if (pGrounded) pCoyoteTimer = 0.14f;
        else pCoyoteTimer = Math.max(0f, pCoyoteTimer - dt);

        if (input.jumpQueued) {
            input.jumpQueued = false;
            if (pCoyoteTimer > 0f) {
                pVy = 7.6f;
                pGrounded = false;
                pCoyoteTimer = 0f;
            }
        }

        pVy = Math.max(-28f, pVy - 21f * dt);
        px += pVx * dt;
        pz += pVz * dt;
        py += pVy * dt;

        // World bounds clamp & building collisions
        float limit = WorldTerrainMath.WORLD_HALF_SIZE - 8f;
        px = WorldTerrainMath.clamp(px, -limit, limit);
        pz = WorldTerrainMath.clamp(pz, -limit, limit);
        float[] resolved = resolveBuildingCollision(px, pz, 0.48f);
        px = resolved[0];
        pz = resolved[1];

        // River water floor guard so player can wade shallow bank cleanly
        float groundY = Math.max(WorldTerrainMath.sampleSurfaceHeight(px, pz), WorldTerrainMath.WATER_LEVEL_Y - 0.55f);
        if (py <= groundY) {
            if (!pGrounded && pVy < -3.0f) {
                eventLand = true;
                camShake = Math.min(0.3f, (-pVy) * 0.015f);
            }
            py = groundY;
            pVy = 0f;
            pGrounded = true;
        } else if (py > groundY + 0.12f) {
            pGrounded = false;
        }

        if (pGrounded && pSpeed > 0.45f) {
            float speedNorm = WorldTerrainMath.clamp01(pSpeed / 6.2f);
            pGaitPhase += dt * (4.5f + speedNorm * 6.5f) * (pSprinting ? 1.25f : 1f);
            stepDistAccum += pSpeed * dt;
            float stride = pSprinting ? 1.9f : (pSpeed > 3.5f ? 1.6f : 1.1f);
            if (stepDistAccum >= stride) {
                stepDistAccum -= stride;
                eventFootstep = true;
            }
        } else {
            pGaitPhase += dt * 1.8f;
            stepDistAccum = 0f;
        }
    }

    private void stepVehicleIdle(float dt) {
        vSpeedMps = moveTowards(vSpeedMps, 0f, 10f * dt);
        vSteerInput = moveTowards(vSteerInput, 0f, 6f * dt);
        vGear = 0;
        vNormRpm = 0f;
        vBrakeLightsOn = false;
        vReverseLightsOn = false;
        vHornActive = false;
        vBodyPitchDeg = moveTowards(vBodyPitchDeg, 0f, 18f * dt);
        vBodyRollDeg = moveTowards(vBodyRollDeg, 0f, 18f * dt);
        vy = lerp(vy, Math.max(WorldTerrainMath.sampleSurfaceHeight(vx, vz), WorldTerrainMath.WATER_LEVEL_Y + 0.05f), dt * 10f);
    }

    private void stepVehicleDriven(float dt) {
        float steerTarget = (input.steerLeft ? -1f : 0f) + (input.steerRight ? 1f : 0f);
        vSteerInput = moveTowards(vSteerInput, steerTarget, 6.2f * dt);
        vHornActive = input.hornHeld;

        float prevSpeed = vSpeedMps;
        vBrakeLightsOn = false;
        vReverseLightsOn = false;

        if (input.handbrakeHeld) {
            vSpeedMps = moveTowards(vSpeedMps, 0f, 22f * dt);
            vBrakeLightsOn = true;
            vGear = Math.abs(vSpeedMps) < 0.5f ? 0 : vGear;
        } else if (input.brakeHeld) {
            if (vSpeedMps > 0.9f) {
                vSpeedMps = moveTowards(vSpeedMps, 0f, 20f * dt);
                vBrakeLightsOn = true;
            } else {
                vSpeedMps = moveTowards(vSpeedMps, -9.5f, 8.5f * dt);
                vGear = -1;
                vReverseLightsOn = true;
                vBrakeLightsOn = Math.abs(vSpeedMps) < 0.6f;
            }
        } else if (input.gasHeld) {
            if (vSpeedMps < -0.9f) {
                vSpeedMps = moveTowards(vSpeedMps, 0f, 18f * dt);
                vBrakeLightsOn = true;
            } else {
                float accel = vSpeedMps < 12f ? 12.5f : (vSpeedMps < 22f ? 8.2f : 5.0f);
                vSpeedMps = Math.min(31.5f, vSpeedMps + accel * dt); // ~113 km/h max
                float kmh = vSpeedMps * 3.6f;
                vGear = Math.min(5, Math.max(1, (int) (kmh / 22f) + 1));
            }
        } else {
            vSpeedMps = moveTowards(vSpeedMps, 0f, 4.2f * dt);
            if (Math.abs(vSpeedMps) < 0.4f) vGear = 0;
        }

        // Steering turn rate proportional to speed with high-speed stability taper (right-handed OpenGL: right turn = -yaw).
        float absSpd = Math.abs(vSpeedMps);
        if (absSpd > 0.25f) {
            float dirSign = vSpeedMps >= 0f ? 1f : -1f;
            float turnScale = lerp(1.0f, 0.48f, WorldTerrainMath.clamp01(absSpd / 28f));
            float lowSpeedRamp = WorldTerrainMath.clamp01(absSpd / 3.8f);
            vYawDeg = normalizeAngle(vYawDeg - vSteerInput * 82f * turnScale * lowSpeedRamp * dirSign * dt);
        }

        float rad = (float) Math.toRadians(vYawDeg);
        float nx = vx + (float) Math.sin(rad) * vSpeedMps * dt;
        float nz = vz + (float) Math.cos(rad) * vSpeedMps * dt;

        // Clamp world bounds
        float limit = WorldTerrainMath.WORLD_HALF_SIZE - 10f;
        if (Math.abs(nx) > limit || Math.abs(nz) > limit) {
            nx = WorldTerrainMath.clamp(nx, -limit, limit);
            nz = WorldTerrainMath.clamp(nz, -limit, limit);
            vSpeedMps *= -0.25f;
            camShake = 0.22f;
        }

        // Prevent driving into solid buildings (bounce & shake slightly!)
        float[] res = resolveBuildingCollision(nx, nz, 1.85f);
        if (Math.hypot(res[0] - nx, res[1] - nz) > 0.04f) {
            if (absSpd > 4f) camShake = Math.min(0.4f, absSpd * 0.025f);
            vSpeedMps *= 0.22f;
        }
        vx = res[0];
        vz = res[1];

        // Terrain height follow with suspension feel
        float targetY = Math.max(WorldTerrainMath.sampleSurfaceHeight(vx, vz), WorldTerrainMath.WATER_LEVEL_Y - 0.15f);
        vy = lerp(vy, targetY, dt * 12f);

        // Visual wheel spin, chassis accel pitch, cornering roll, road bump suspension bob.
        vWheelSpinRad += (vSpeedMps / 0.39f) * dt;
        float accel = (vSpeedMps - prevSpeed) / dt;
        float targetPitch = WorldTerrainMath.clamp(-accel * 0.28f, -4.5f, 4.5f);
        float targetRoll = WorldTerrainMath.clamp(vSteerInput * (absSpd / 18f) * 5.2f, -6.5f, 6.5f);
        vBodyPitchDeg = lerp(vBodyPitchDeg, targetPitch, dt * 8f);
        vBodyRollDeg = lerp(vBodyRollDeg, targetRoll, dt * 8f);
        vSuspBob = (float) Math.sin(vWheelSpinRad * 0.45f) * 0.025f * WorldTerrainMath.clamp01(absSpd / 12f);

        float kmh = absSpd * 3.6f;
        float inGear = vGear <= 0 ? WorldTerrainMath.clamp01(kmh / 35f + (input.gasHeld ? 0.3f : 0f))
                : WorldTerrainMath.clamp01((kmh - (vGear - 1) * 18f) / 28f);
        vNormRpm = lerp(vNormRpm, WorldTerrainMath.clamp01(inGear + (input.gasHeld ? 0.15f : 0f)), dt * 7f);
    }

    private void stepCamera(float dt) {
        boolean veh = (mode == MODE_IN_VEHICLE);
        if (veh && camIdleTimer > 1.4f && Math.abs(vSpeedMps) > 1.4f) {
            float targetYaw = vSpeedMps >= 0f ? vYawDeg : normalizeAngle(vYawDeg + 180f);
            camYawDeg = lerpAngle(camYawDeg, targetYaw, dt * 3.4f);
            camPitchDeg = lerp(camPitchDeg, 16f, dt * 1.8f);
        }

        float tx = veh ? vx : px;
        float ty = veh ? (vy + 2.0f) : (py + 1.55f);
        float tz = veh ? vz : pz;
        float sharp = 1f - (float) Math.exp(-12f * dt);
        camPivotX = lerp(camPivotX, tx, sharp);
        camPivotY = lerp(camPivotY, ty, sharp);
        camPivotZ = lerp(camPivotZ, tz, sharp);

        float targetDist = veh ? (7.6f + WorldTerrainMath.clamp01(Math.abs(vSpeedMps) / 28f) * 1.8f) : 5.2f;
        camDist = lerp(camDist, targetDist, dt * 6f);
        camShake = moveTowards(camShake, 0f, 1.4f * dt);
    }

    private boolean isPointInsideAnyBuilding(float x, float z, float radius) {
        for (int i = 0; i < layout.buildings.size(); i++) {
            VillageLayout.Building b = layout.buildings.get(i);
            float rad = (float) Math.toRadians(b.yawDeg);
            float cos = (float) Math.cos(rad);
            float sin = (float) Math.sin(rad);
            float dx = x - b.x, dz = z - b.z;
            // Inverse of addBoxRotY: world = (lx*cos + lz*sin, -lx*sin + lz*cos)
            float lx = dx * cos - dz * sin;
            float lz = dx * sin + dz * cos;
            float hw = b.w * 0.5f + radius;
            float hd = b.d * 0.5f + radius;
            if (Math.abs(lx) < hw && Math.abs(lz) < hd) return true;
        }
        return false;
    }

    private float[] resolveBuildingCollision(float x, float z, float radius) {
        float rx = x, rz = z;
        for (int i = 0; i < layout.buildings.size(); i++) {
            VillageLayout.Building b = layout.buildings.get(i);
            // Allow driving cleanly under the Petrol Pump canopy (only collide with office/columns center)
            float hw = b.w * 0.5f;
            float hd = b.d * 0.5f;
            if (b.kind == VillageLayout.BLD_PETROL) {
                hw = 2.6f;
                hd = 1.2f;
            }
            float rad = (float) Math.toRadians(b.yawDeg);
            float cos = (float) Math.cos(rad);
            float sin = (float) Math.sin(rad);
            float dx = rx - b.x;
            float dz = rz - b.z;
            // World -> local (inverse of addBoxRotY)
            float lx = dx * cos - dz * sin;
            float lz = dx * sin + dz * cos;

            float cx = WorldTerrainMath.clamp(lx, -hw, hw);
            float cz = WorldTerrainMath.clamp(lz, -hd, hd);
            float ex = lx - cx;
            float ez = lz - cz;
            float distSq = ex * ex + ez * ez;
            if (distSq < radius * radius) {
                if (distSq > 1e-6f) {
                    float d = (float) Math.sqrt(distSq);
                    float push = radius - d;
                    lx += (ex / d) * push;
                    lz += (ez / d) * push;
                } else {
                    float penX = hw + radius - Math.abs(lx);
                    float penZ = hd + radius - Math.abs(lz);
                    if (penX < penZ) lx += (lx >= 0 ? penX : -penX);
                    else lz += (lz >= 0 ? penZ : -penZ);
                }
                // Local -> world (same as addBoxRotY)
                rx = b.x + lx * cos + lz * sin;
                rz = b.z - lx * sin + lz * cos;
            }
        }
        return new float[]{rx, rz};
    }

    public float getSpeedKmh() {
        return Math.abs(vSpeedMps) * 3.6f;
    }

    private static float lerp(float a, float b, float t) {
        return WorldTerrainMath.lerp(a, b, t);
    }

    private static float moveTowards(float c, float t, float d) {
        if (Math.abs(t - c) <= d) return t;
        return c + (t > c ? d : -d);
    }

    private static float normalizeAngle(float a) {
        a %= 360f;
        return a < 0f ? a + 360f : a;
    }

    private static float deltaAngle(float a, float b) {
        return ((b - a) % 360f + 540f) % 360f - 180f;
    }

    private static float moveTowardsAngle(float a, float b, float maxD) {
        float d = deltaAngle(a, b);
        if (Math.abs(d) <= maxD) return normalizeAngle(b);
        return normalizeAngle(a + (d > 0f ? maxD : -maxD));
    }

    private static float lerpAngle(float a, float b, float t) {
        return normalizeAngle(a + deltaAngle(a, b) * WorldTerrainMath.clamp01(t));
    }
}
