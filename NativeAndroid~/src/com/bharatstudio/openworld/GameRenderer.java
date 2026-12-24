package com.bharatstudio.openworld;

import android.opengl.GLES20;
import android.opengl.GLSurfaceView;
import android.opengl.Matrix;
import javax.microedition.khronos.egl.EGLConfig;
import javax.microedition.khronos.opengles.GL10;

/**
 * Hardware-accelerated OpenGL ES 3D renderer drawing the sunlit Indian village,
 * river water, bridge, articulated third-person player, and drivable Village SUV at 60 FPS.
 */
public final class GameRenderer implements GLSurfaceView.Renderer {
    private final GameState state;
    private ShaderProgram shader;

    private MeshBuilder.GpuMesh worldMesh;
    private MeshBuilder.GpuMesh waterMesh;
    private MeshBuilder.GpuMesh unitCube;
    private MeshBuilder.GpuMesh wheelMesh;
    private MeshBuilder.GpuMesh lampBulbsMesh;

    private final float[] projMatrix = new float[16];
    private final float[] viewMatrix = new float[16];
    private final float[] modelMatrix = new float[16];
    private final float[] mvpMatrix = new float[16];
    private final float[] tempMatrix = new float[16];

    private long lastFrameNs = System.nanoTime();
    private float camPosX, camPosY, camPosZ;

    public GameRenderer(GameState state) {
        this.state = state;
    }

    @Override
    public void onSurfaceCreated(GL10 gl, EGLConfig config) {
        GLES20.glEnable(GLES20.GL_DEPTH_TEST);
        GLES20.glEnable(GLES20.GL_CULL_FACE);
        GLES20.glCullFace(GLES20.GL_BACK);
        GLES20.glEnable(GLES20.GL_BLEND);
        GLES20.glBlendFunc(GLES20.GL_SRC_ALPHA, GLES20.GL_ONE_MINUS_SRC_ALPHA);

        shader = new ShaderProgram();
        worldMesh = buildVillageWorldMesh();
        waterMesh = buildRiverWaterMesh();
        lampBulbsMesh = buildLampBulbsMesh();

        MeshBuilder cubeMb = new MeshBuilder();
        cubeMb.addBox(0f, 0f, 0f, 1f, 1f, 1f, 1f, 1f, 1f);
        unitCube = cubeMb.uploadToGpu();

        MeshBuilder wheelMb = new MeshBuilder();
        // Wheel cylinder centered along X axle
        float r = 0.39f, hw = 0.145f;
        int segs = 12;
        for (int i = 0; i < segs; i++) {
            float a0 = (float) (i * 2.0 * Math.PI / segs);
            float a1 = (float) ((i + 1) * 2.0 * Math.PI / segs);
            float y0 = (float) Math.sin(a0) * r, z0 = (float) Math.cos(a0) * r;
            float y1 = (float) Math.sin(a1) * r, z1 = (float) Math.cos(a1) * r;
            float tread = (i % 2 == 0) ? 0.11f : 0.15f;
            wheelMb.addQuadFlat(-hw, y0, z0, -hw, y1, z1, hw, y1, z1, hw, y0, z0, tread, tread, tread);
            // Outer rims
            float rimC = (i % 2 == 0) ? 0.78f : 0.56f;
            wheelMb.addTri(hw + 0.005f, 0f, 0f, 1f, 0f, 0f, rimC, rimC, rimC + 0.03f,
                    hw + 0.005f, y0 * 0.62f, z0 * 0.62f, 1f, 0f, 0f, 0.72f, 0.74f, 0.78f,
                    hw + 0.005f, y1 * 0.62f, z1 * 0.62f, 1f, 0f, 0f, 0.72f, 0.74f, 0.78f);
            wheelMb.addTri(-hw - 0.005f, 0f, 0f, -1f, 0f, 0f, rimC, rimC, rimC + 0.03f,
                    -hw - 0.005f, y1 * 0.62f, z1 * 0.62f, -1f, 0f, 0f, 0.72f, 0.74f, 0.78f,
                    -hw - 0.005f, y0 * 0.62f, z0 * 0.62f, -1f, 0f, 0f, 0.72f, 0.74f, 0.78f);
        }
        wheelMesh = wheelMb.uploadToGpu();
        lastFrameNs = System.nanoTime();
    }

    @Override
    public void onSurfaceChanged(GL10 gl, int width, int height) {
        GLES20.glViewport(0, 0, width, height);
        float aspect = (float) width / Math.max(1, height);
        Matrix.perspectiveM(projMatrix, 0, 62f, aspect, 0.35f, 380f);
    }

    @Override
    public void onDrawFrame(GL10 gl) {
        long now = System.nanoTime();
        float dt = (now - lastFrameNs) / 1e9f;
        lastFrameNs = now;
        if (dt > 0.0005f && dt < 0.5f) {
            state.fpsSmoothed = WorldTerrainMath.lerp(state.fpsSmoothed, 1f / dt, 0.08f);
        }

        state.step(dt);

        // Compute day-night sun & sky colors
        float hr = state.timeOfDayHours;
        float sunElev = (float) Math.sin((hr - 6f) / 12f * Math.PI);
        float daylight = WorldTerrainMath.clamp01((sunElev + 0.16f) / 0.45f);
        float sunsetGlow = (sunElev > -0.10f && sunElev < 0.28f)
                ? WorldTerrainMath.clamp01((1f - Math.abs(sunElev - 0.08f) / 0.19f) * 0.72f) : 0f;

        float skyR = WorldTerrainMath.lerp(0.08f, 0.46f, daylight);
        float skyG = WorldTerrainMath.lerp(0.11f, 0.70f, daylight);
        float skyB = WorldTerrainMath.lerp(0.22f, 0.94f, daylight);
        skyR = WorldTerrainMath.lerp(skyR, 0.94f, sunsetGlow);
        skyG = WorldTerrainMath.lerp(skyG, 0.56f, sunsetGlow);
        skyB = WorldTerrainMath.lerp(skyB, 0.34f, sunsetGlow);

        GLES20.glClearColor(skyR, skyG, skyB, 1f);
        GLES20.glClear(GLES20.GL_COLOR_BUFFER_BIT | GLES20.GL_DEPTH_BUFFER_BIT);

        // Camera position behind orbit pivot
        float yawRad = (float) Math.toRadians(state.camYawDeg);
        float pitchRad = (float) Math.toRadians(state.camPitchDeg);
        float cp = (float) Math.cos(pitchRad), sp = (float) Math.sin(pitchRad);
        camPosX = state.camPivotX - (float) Math.sin(yawRad) * cp * state.camDist;
        camPosY = state.camPivotY + sp * state.camDist;
        camPosZ = state.camPivotZ - (float) Math.cos(yawRad) * cp * state.camDist;

        // Prevent camera clipping below ground
        float camGround = WorldTerrainMath.sampleSurfaceHeight(camPosX, camPosZ) + 0.7f;
        if (camPosY < camGround) camPosY = camGround;

        if (state.camShake > 0.005f) {
            float t = (now % 1_000_000_000L) * 1e-9f;
            camPosX += (float) Math.sin(t * 53f) * state.camShake * 0.35f;
            camPosY += (float) Math.cos(t * 67f) * state.camShake * 0.35f;
        }

        Matrix.setLookAtM(viewMatrix, 0, camPosX, camPosY, camPosZ,
                state.camPivotX, state.camPivotY, state.camPivotZ, 0f, 1f, 0f);

        GLES20.glUseProgram(shader.programId);

        // Sun direction
        float sunAz = (float) Math.toRadians(WorldTerrainMath.lerp(75f, 255f, WorldTerrainMath.clamp01((hr - 5f) / 14f)));
        float sunDirY = Math.max(0.18f, sunElev > 0 ? sunElev : 0.45f);
        float sunDirX = (float) Math.cos(sunAz) * (1f - sunDirY * 0.4f);
        float sunDirZ = (float) Math.sin(sunAz) * (1f - sunDirY * 0.4f);
        float sdLen = (float) Math.sqrt(sunDirX * sunDirX + sunDirY * sunDirY + sunDirZ * sunDirZ);
        GLES20.glUniform3f(shader.uSunDir, sunDirX / sdLen, sunDirY / sdLen, sunDirZ / sdLen);

        if (sunElev > 0f) {
            GLES20.glUniform3f(shader.uSunColor,
                    WorldTerrainMath.lerp(1.0f, 1.0f, daylight),
                    WorldTerrainMath.lerp(0.68f, 0.96f, Math.min(1f, sunElev * 1.4f)),
                    WorldTerrainMath.lerp(0.38f, 0.86f, Math.min(1f, sunElev * 1.4f)));
        } else {
            GLES20.glUniform3f(shader.uSunColor, 0.32f, 0.42f, 0.62f);
        }

        GLES20.glUniform3f(shader.uAmbientSky,
                WorldTerrainMath.lerp(0.16f, 0.48f, daylight),
                WorldTerrainMath.lerp(0.20f, 0.52f, daylight),
                WorldTerrainMath.lerp(0.32f, 0.60f, daylight));
        GLES20.glUniform3f(shader.uAmbientGround,
                WorldTerrainMath.lerp(0.12f, 0.34f, daylight),
                WorldTerrainMath.lerp(0.11f, 0.30f, daylight),
                WorldTerrainMath.lerp(0.14f, 0.24f, daylight));
        GLES20.glUniform3f(shader.uFogColor,
                WorldTerrainMath.lerp(skyR, 0.82f, 0.18f * daylight),
                WorldTerrainMath.lerp(skyG, 0.80f, 0.18f * daylight),
                WorldTerrainMath.lerp(skyB, 0.74f, 0.18f * daylight));
        GLES20.glUniform1f(shader.uFogDensity, WorldTerrainMath.lerp(0.0056f, 0.0034f, daylight));
        GLES20.glUniform3f(shader.uCamPos, camPosX, camPosY, camPosZ);

        // Draw static village world mesh
        Matrix.setIdentityM(modelMatrix, 0);
        drawMesh(worldMesh, modelMatrix, 0f, 1f);

        // Streetlamp glowing bulbs at dusk/night
        drawMesh(lampBulbsMesh, modelMatrix, state.isNightOrDusk() ? 0.95f : 0.05f, 1f);

        // Draw Player if on foot
        if (state.mode == GameState.MODE_ON_FOOT) {
            drawPlayer();
        }

        // Draw Village SUV
        drawVehicleSUV();

        // Draw transparent river water last
        GLES20.glDepthMask(false);
        Matrix.setIdentityM(modelMatrix, 0);
        drawMesh(waterMesh, modelMatrix, daylight * 0.08f, 0.74f);
        GLES20.glDepthMask(true);
    }

    private void drawPlayer() {
        float swing = state.pSpeed > 0.25f ? (float) Math.sin(state.pGaitPhase) * (state.pSprinting ? 42f : 28f) : (float) Math.sin(state.pGaitPhase) * 3f;
        float bob = (state.pGrounded && state.pSpeed > 0.25f) ? Math.abs((float) Math.sin(state.pGaitPhase)) * 0.06f : 0f;
        float lean = state.pSprinting ? 14f : (state.pSpeed > 0.5f ? 7f : 0f);
        if (!state.pGrounded) swing = 26f;

        float[] base = new float[16];
        Matrix.setIdentityM(base, 0);
        Matrix.translateM(base, 0, state.px, state.py + bob, state.pz);
        Matrix.rotateM(base, 0, state.pYawDeg, 0f, 1f, 0f);

        // Torso (warm saffron-rust casual shirt)
        drawPart(base, 0f, 1.18f, 0f, lean, 0f, 0.42f, 0.56f, 0.25f, 0.86f, 0.36f, 0.16f, 0f, 1f);
        // Belt
        drawPart(base, 0f, 0.89f, 0f, 0f, 0f, 0.38f, 0.08f, 0.23f, 0.18f, 0.13f, 0.10f, 0f, 1f);
        // Head + hair + sunglasses
        drawPart(base, 0f, 1.61f, 0f, 0f, 0f, 0.25f, 0.28f, 0.25f, 0.64f, 0.43f, 0.29f, 0f, 1f);
        drawPart(base, 0f, 1.72f, -0.02f, 0f, 0f, 0.26f, 0.14f, 0.27f, 0.08f, 0.07f, 0.06f, 0f, 1f);
        drawPart(base, 0f, 1.62f, 0.125f, 0f, 0f, 0.20f, 0.05f, 0.04f, 0.08f, 0.08f, 0.10f, 0f, 1f);

        // Arms
        drawLimb(base, -0.27f, 1.41f, 0f, -swing * 0.85f, 0.12f, 0.52f, 0.12f, 0.86f, 0.36f, 0.16f);
        drawLimb(base, 0.27f, 1.41f, 0f, swing * 0.85f, 0.12f, 0.52f, 0.12f, 0.86f, 0.36f, 0.16f);
        // Legs (blue jeans) + dark shoes
        drawLimb(base, -0.11f, 0.86f, 0f, swing, 0.15f, 0.82f, 0.16f, 0.15f, 0.24f, 0.40f);
        drawLimb(base, 0.11f, 0.86f, 0f, -swing, 0.15f, 0.82f, 0.16f, 0.15f, 0.24f, 0.40f);
    }

    private void drawLimb(float[] parent, float px, float py, float pz, float swingDeg, float sx, float sy, float sz, float r, float g, float b) {
        Matrix.setIdentityM(tempMatrix, 0);
        Matrix.translateM(tempMatrix, 0, px, py, pz);
        Matrix.rotateM(tempMatrix, 0, swingDeg, 1f, 0f, 0f);
        Matrix.translateM(tempMatrix, 0, 0f, -sy * 0.5f, 0f);
        Matrix.scaleM(tempMatrix, 0, sx, sy, sz);
        Matrix.multiplyMM(modelMatrix, 0, parent, 0, tempMatrix, 0);
        drawColorBox(modelMatrix, r, g, b, 0f, 1f);
    }

    private void drawVehicleSUV() {
        float[] base = new float[16];
        Matrix.setIdentityM(base, 0);
        Matrix.translateM(base, 0, state.vx, state.vy + state.vSuspBob, state.vz);
        Matrix.rotateM(base, 0, state.vYawDeg, 0f, 1f, 0f);
        Matrix.rotateM(base, 0, state.vBodyPitchDeg, 1f, 0f, 0f);
        Matrix.rotateM(base, 0, state.vBodyRollDeg, 0f, 0f, 1f);

        // Rugged white Indian compact SUV chassis
        drawPart(base, 0f, 0.78f, 0f, 0f, 0f, 1.90f, 0.58f, 4.30f, 0.90f, 0.89f, 0.85f, 0f, 1f);
        drawPart(base, 0f, 0.48f, 0f, 0f, 0f, 1.95f, 0.22f, 4.36f, 0.14f, 0.15f, 0.16f, 0f, 1f);
        drawPart(base, 0f, 1.09f, 1.35f, 0f, 0f, 1.84f, 0.16f, 1.48f, 0.92f, 0.91f, 0.87f, 0f, 1f);
        drawPart(base, 0f, 1.48f, -0.35f, 0f, 0f, 1.76f, 0.82f, 2.58f, 0.90f, 0.89f, 0.85f, 0f, 1f);

        // Tinted windows & windshield
        drawPart(base, 0f, 1.46f, 0.94f, -15f, 0f, 1.62f, 0.56f, 0.10f, 0.12f, 0.20f, 0.26f, 0f, 0.9f);
        drawPart(base, 0f, 1.48f, -1.66f, 0f, 0f, 1.56f, 0.52f, 0.08f, 0.12f, 0.20f, 0.26f, 0f, 0.9f);
        drawPart(base, -0.89f, 1.48f, -0.35f, 0f, 0f, 0.06f, 0.48f, 2.24f, 0.12f, 0.20f, 0.26f, 0f, 0.9f);
        drawPart(base, 0.89f, 1.48f, -0.35f, 0f, 0f, 0.06f, 0.48f, 2.24f, 0.12f, 0.20f, 0.26f, 0f, 0.9f);

        // Roof rails, grille, bumpers, rear spare tire, number plates
        drawPart(base, -0.70f, 1.94f, -0.40f, 0f, 0f, 0.08f, 0.08f, 1.95f, 0.15f, 0.16f, 0.17f, 0f, 1f);
        drawPart(base, 0.70f, 1.94f, -0.40f, 0f, 0f, 0.08f, 0.08f, 1.95f, 0.15f, 0.16f, 0.17f, 0f, 1f);
        drawPart(base, 0f, 0.88f, 2.16f, 0f, 0f, 1.10f, 0.34f, 0.08f, 0.14f, 0.15f, 0.17f, 0f, 1f);
        drawPart(base, 0f, 0.88f, 2.19f, 0f, 0f, 1.12f, 0.07f, 0.04f, 0.82f, 0.84f, 0.88f, 0.12f, 1f);
        drawPart(base, 0f, 0.48f, 2.22f, 0f, 0f, 1.94f, 0.24f, 0.18f, 0.14f, 0.15f, 0.17f, 0f, 1f);
        drawPart(base, 0f, 0.48f, -2.22f, 0f, 0f, 1.94f, 0.24f, 0.18f, 0.14f, 0.15f, 0.17f, 0f, 1f);
        drawPart(base, 0f, 1.04f, -2.24f, 0f, 0f, 0.68f, 0.68f, 0.26f, 0.12f, 0.12f, 0.13f, 0f, 1f); // Spare tire

        // Headlights, brake lights & reverse lights
        float hEmit = state.vHeadlightsOn ? 0.95f : 0f;
        drawPart(base, -0.68f, 0.88f, 2.16f, 0f, 0f, 0.34f, 0.20f, 0.08f, 1.0f, 0.95f, 0.78f, hEmit, 1f);
        drawPart(base, 0.68f, 0.88f, 2.16f, 0f, 0f, 0.34f, 0.20f, 0.08f, 1.0f, 0.95f, 0.78f, hEmit, 1f);

        float bEmit = state.vBrakeLightsOn ? 0.95f : (state.vHeadlightsOn ? 0.32f : 0f);
        float brR = state.vBrakeLightsOn ? 1.0f : 0.42f;
        drawPart(base, -0.74f, 0.96f, -2.16f, 0f, 0f, 0.24f, 0.34f, 0.08f, brR, 0.06f, 0.05f, bEmit, 1f);
        drawPart(base, 0.74f, 0.96f, -2.16f, 0f, 0f, 0.24f, 0.34f, 0.08f, brR, 0.06f, 0.05f, bEmit, 1f);

        if (state.vReverseLightsOn) {
            drawPart(base, -0.74f, 0.70f, -2.16f, 0f, 0f, 0.22f, 0.12f, 0.08f, 1f, 0.96f, 0.85f, 0.85f, 1f);
            drawPart(base, 0.74f, 0.70f, -2.16f, 0f, 0f, 0.22f, 0.12f, 0.08f, 1f, 0.96f, 0.85f, 0.85f, 1f);
        }

        // Translucent warm headlight ground beams at night
        if (state.vHeadlightsOn && state.isNightOrDusk()) {
            drawPart(base, -0.68f, 0.24f, 6.2f, 4f, 0f, 1.6f, 0.05f, 8.0f, 1f, 0.92f, 0.65f, 0.9f, 0.22f);
            drawPart(base, 0.68f, 0.24f, 6.2f, 4f, 0f, 1.6f, 0.05f, 8.0f, 1f, 0.92f, 0.65f, 0.9f, 0.22f);
        }

        // 4 Rotating + steering wheels
        float spinDeg = (float) Math.toDegrees(state.vWheelSpinRad);
        float steerDeg = -state.vSteerInput * 28f;
        float[][] wPos = {{-0.94f, 0.39f, 1.38f}, {0.94f, 0.39f, 1.38f}, {-0.94f, 0.39f, -1.36f}, {0.94f, 0.39f, -1.36f}};
        for (int i = 0; i < 4; i++) {
            Matrix.setIdentityM(tempMatrix, 0);
            Matrix.translateM(tempMatrix, 0, wPos[i][0], wPos[i][1], wPos[i][2]);
            if (i < 2) Matrix.rotateM(tempMatrix, 0, steerDeg, 0f, 1f, 0f);
            Matrix.rotateM(tempMatrix, 0, spinDeg, 1f, 0f, 0f);
            Matrix.multiplyMM(modelMatrix, 0, base, 0, tempMatrix, 0);
            drawMesh(wheelMesh, modelMatrix, 0f, 1f);
        }
    }

    private void drawPart(float[] parent, float x, float y, float z, float pitchDeg, float yawDeg,
                          float sx, float sy, float sz, float r, float g, float b, float emit, float alpha) {
        Matrix.setIdentityM(tempMatrix, 0);
        Matrix.translateM(tempMatrix, 0, x, y, z);
        if (yawDeg != 0f) Matrix.rotateM(tempMatrix, 0, yawDeg, 0f, 1f, 0f);
        if (pitchDeg != 0f) Matrix.rotateM(tempMatrix, 0, pitchDeg, 1f, 0f, 0f);
        Matrix.scaleM(tempMatrix, 0, sx, sy, sz);
        Matrix.multiplyMM(modelMatrix, 0, parent, 0, tempMatrix, 0);
        drawColorBox(modelMatrix, r, g, b, emit, alpha);
    }

    private void drawColorBox(float[] model, float r, float g, float b, float emit, float alpha) {
        GLES20.glUniform1f(shader.uEmission, emit);
        GLES20.glUniform1f(shader.uAlpha, alpha);
        GLES20.glUniformMatrix4fv(shader.uModel, 1, false, model, 0);
        Matrix.multiplyMM(mvpMatrix, 0, viewMatrix, 0, model, 0);
        Matrix.multiplyMM(mvpMatrix, 0, projMatrix, 0, mvpMatrix, 0);
        GLES20.glUniformMatrix4fv(shader.uMVP, 1, false, mvpMatrix, 0);

        GLES20.glBindBuffer(GLES20.GL_ARRAY_BUFFER, unitCube.vboId);
        GLES20.glEnableVertexAttribArray(shader.aPos);
        GLES20.glVertexAttribPointer(shader.aPos, 3, GLES20.GL_FLOAT, false, MeshBuilder.STRIDE_BYTES, 0);
        GLES20.glEnableVertexAttribArray(shader.aNorm);
        GLES20.glVertexAttribPointer(shader.aNorm, 3, GLES20.GL_FLOAT, false, MeshBuilder.STRIDE_BYTES, 12);
        GLES20.glDisableVertexAttribArray(shader.aCol);
        GLES20.glVertexAttrib3f(shader.aCol, r, g, b);
        GLES20.glDrawArrays(GLES20.GL_TRIANGLES, 0, unitCube.vertexCount);
        GLES20.glBindBuffer(GLES20.GL_ARRAY_BUFFER, 0);
    }

    private void drawMesh(MeshBuilder.GpuMesh mesh, float[] model, float emit, float alpha) {
        GLES20.glUniform1f(shader.uEmission, emit);
        GLES20.glUniform1f(shader.uAlpha, alpha);
        GLES20.glUniformMatrix4fv(shader.uModel, 1, false, model, 0);
        Matrix.multiplyMM(mvpMatrix, 0, viewMatrix, 0, model, 0);
        Matrix.multiplyMM(mvpMatrix, 0, projMatrix, 0, mvpMatrix, 0);
        GLES20.glUniformMatrix4fv(shader.uMVP, 1, false, mvpMatrix, 0);

        GLES20.glBindBuffer(GLES20.GL_ARRAY_BUFFER, mesh.vboId);
        GLES20.glEnableVertexAttribArray(shader.aPos);
        GLES20.glVertexAttribPointer(shader.aPos, 3, GLES20.GL_FLOAT, false, MeshBuilder.STRIDE_BYTES, 0);
        GLES20.glEnableVertexAttribArray(shader.aNorm);
        GLES20.glVertexAttribPointer(shader.aNorm, 3, GLES20.GL_FLOAT, false, MeshBuilder.STRIDE_BYTES, 12);
        GLES20.glEnableVertexAttribArray(shader.aCol);
        GLES20.glVertexAttribPointer(shader.aCol, 3, GLES20.GL_FLOAT, false, MeshBuilder.STRIDE_BYTES, 24);
        GLES20.glDrawArrays(GLES20.GL_TRIANGLES, 0, mesh.vertexCount);
        GLES20.glBindBuffer(GLES20.GL_ARRAY_BUFFER, 0);
    }

    private MeshBuilder.GpuMesh buildVillageWorldMesh() {
        MeshBuilder mb = new MeshBuilder();
        VillageLayout l = state.layout;

        // 1. Terrain mesh (68x68 grid for fast load + silky 60 FPS on Dimensity)
        int res = 68;
        float half = WorldTerrainMath.WORLD_HALF_SIZE;
        float step = (half * 2f) / res;
        for (int gz = 0; gz < res; gz++) {
            float z0 = -half + gz * step, z1 = z0 + step;
            for (int gx = 0; gx < res; gx++) {
                float x0 = -half + gx * step, x1 = x0 + step;
                float y00 = WorldTerrainMath.sampleTerrainHeight(x0, z0);
                float y10 = WorldTerrainMath.sampleTerrainHeight(x1, z0);
                float y11 = WorldTerrainMath.sampleTerrainHeight(x1, z1);
                float y01 = WorldTerrainMath.sampleTerrainHeight(x0, z1);
                int biome = WorldTerrainMath.classifyBiome((x0 + x1) * 0.5f, (z0 + z1) * 0.5f);
                float[] c = biomeColor(biome, (y00 + y11) * 0.5f, (gx + gz) & 1);
                mb.addQuadFlat(x0, y00, z0, x0, y01, z1, x1, y11, z1, x1, y10, z0, c[0], c[1], c[2]);
            }
        }

        // 2. Asphalt roads & dirt loop ribbons
        float bMin = l.bridgeCenterZ - l.bridgeLen * 0.5f;
        float bMax = l.bridgeCenterZ + l.bridgeLen * 0.5f;
        addRoad(mb, 0f, bMax, 0f, 140f, 9.0f, 0.08f, 0.22f, 0.22f, 0.24f, true);
        addRoad(mb, 0f, -140f, 0f, bMin, 9.0f, 0.08f, 0.22f, 0.22f, 0.24f, true);
        addRoad(mb, -118f, 0f, -4.5f, 0f, 7.6f, 0.07f, 0.23f, 0.23f, 0.25f, true);
        addRoad(mb, 4.5f, 0f, 118f, 0f, 7.6f, 0.07f, 0.23f, 0.23f, 0.25f, true);

        addRoad(mb, -48f, -34f, -48f, 48f, 5.2f, 0.06f, 0.62f, 0.47f, 0.31f, false);
        addRoad(mb, 48f, -34f, 48f, 48f, 5.2f, 0.06f, 0.62f, 0.47f, 0.31f, false);
        addRoad(mb, -48f, 48f, 48f, 48f, 5.2f, 0.06f, 0.62f, 0.47f, 0.31f, false);
        addRoad(mb, -48f, -34f, 48f, -34f, 5.2f, 0.06f, 0.62f, 0.47f, 0.31f, false);

        // 3. Concrete bridge over river with sloped ramps & yellow guardrails
        float bz = l.bridgeCenterZ, bw = l.bridgeWidth, bl = l.bridgeLen;
        mb.addBox(0f, 0.0f, bz, bw, 0.5f, bl, 0.25f, 0.25f, 0.27f);
        mb.addBox(-bw * 0.5f + 0.35f, 0.52f, bz, 0.7f, 0.52f, bl, 0.70f, 0.67f, 0.61f);
        mb.addBox(bw * 0.5f - 0.35f, 0.52f, bz, 0.7f, 0.52f, bl, 0.70f, 0.67f, 0.61f);
        mb.addBox(-bw * 0.5f + 0.3f, 1.18f, bz, 0.28f, 0.24f, bl, 0.90f, 0.70f, 0.14f);
        mb.addBox(bw * 0.5f - 0.3f, 1.18f, bz, 0.28f, 0.24f, bl, 0.90f, 0.70f, 0.14f);
        mb.addBoxTransform(0f, -0.22f, bz + bl * 0.5f + 2.4f, bw, 0.4f, 5.2f, 0f, 5.5f, 0.24f, 0.24f, 0.26f);
        mb.addBoxTransform(0f, -0.22f, bz - bl * 0.5f - 2.4f, bw, 0.4f, 5.2f, 0f, -5.5f, 0.24f, 0.24f, 0.26f);
        for (int p = -1; p <= 1; p++) {
            mb.addBox(-bw * 0.36f, -2.0f, bz + p * bl * 0.28f, 1.1f, 4.0f, 1.4f, 0.62f, 0.60f, 0.55f);
            mb.addBox(bw * 0.36f, -2.0f, bz + p * bl * 0.28f, 1.1f, 4.0f, 1.4f, 0.62f, 0.60f, 0.55f);
        }

        // 4. Farms (yellow mustard, golden wheat, green sugarcane)
        for (VillageLayout.FarmPlot f : l.farms) {
            float cr = 0.86f, cg = 0.72f, cb = 0.12f, ch = 0.7f;
            if ("Wheat".equals(f.crop)) { cr = 0.78f; cg = 0.65f; cb = 0.28f; }
            else if ("Sugarcane".equals(f.crop)) { cr = 0.24f; cg = 0.52f; cb = 0.18f; ch = 1.4f; }
            float rd = (f.d - 2.4f) / 4f;
            for (int r = 0; r < 4; r++) {
                float rz = f.z - f.d * 0.5f + 1.2f + rd * (r + 0.5f);
                mb.addBox(f.x, f.y + ch * 0.5f, rz, f.w - 1.8f, ch, rd * 0.76f, cr, cg, cb);
            }
        }

        // 5. Village buildings
        for (VillageLayout.Building b : l.buildings) {
            addBuilding(mb, b);
        }

        // 6. Trees & palms
        for (VillageLayout.Tree t : l.trees) {
            addTree(mb, t);
        }

        // 7. Props (lamps, poles, signs, milestones, boulders, bushes)
        for (VillageLayout.Prop p : l.props) {
            addProp(mb, p);
        }

        return mb.uploadToGpu();
    }

    private void addRoad(MeshBuilder mb, float x0, float z0, float x1, float z1, float width, float yOff,
                         float r, float g, float b, boolean dashes) {
        float dx = x1 - x0, dz = z1 - z0;
        float len = (float) Math.hypot(dx, dz);
        if (len < 1f) return;
        float fx = dx / len, fz = dz / len;
        float rx = fz, rz = -fx;
        int segs = Math.max(4, (int) (len / 6f));
        for (int i = 0; i < segs; i++) {
            float t0 = (float) i / segs, t1 = (float) (i + 1) / segs;
            float ax = x0 + dx * t0, az = z0 + dz * t0;
            float bx = x0 + dx * t1, bz = z0 + dz * t1;
            float ay = WorldTerrainMath.sampleTerrainHeight(ax, az) + yOff;
            float by = WorldTerrainMath.sampleTerrainHeight(bx, bz) + yOff;
            float hw = width * 0.5f;
            mb.addQuadFlat(
                    ax - rx * hw, ay, az - rz * hw,
                    bx - rx * hw, by, bz - rz * hw,
                    bx + rx * hw, by, bz + rz * hw,
                    ax + rx * hw, ay, az + rz * hw, r, g, b);
        }
        if (dashes) {
            int n = (int) (len / 8f);
            float yaw = (float) Math.toDegrees(Math.atan2(fx, fz));
            for (int i = 1; i < n; i++) {
                float px = x0 + fx * (i * 8f), pz = z0 + fz * (i * 8f);
                if (Math.abs(px) < 5.5f && Math.abs(pz) < 5.5f) continue;
                float py = WorldTerrainMath.sampleTerrainHeight(px, pz) + yOff + 0.03f;
                mb.addBoxRotY(px, py, pz, 0.22f, 0.04f, 3.0f, yaw, 0.94f, 0.90f, 0.78f);
            }
        }
    }

    private void addBuilding(MeshBuilder mb, VillageLayout.Building b) {
        float x = b.x, y = b.y, z = b.z, w = b.w, h = b.h, d = b.d, yaw = b.yawDeg;
        if (b.kind == VillageLayout.BLD_PETROL) {
            mb.addBoxRotY(x, y + 0.14f, z, w, 0.28f, d, yaw, 0.84f, 0.80f, 0.73f);
            mb.addBoxRotY(x, y + h - 0.5f, z, w, 0.85f, d, yaw, 0.09f, 0.27f, 0.62f);
            mb.addBoxRotY(x, y + h - 0.02f, z, w + 0.2f, 0.34f, d + 0.2f, yaw, 0.92f, 0.36f, 0.08f);
            addLocalBox(mb, b, -w * 0.36f, h * 0.45f, -d * 0.34f, 0.42f, h - 0.8f, 0.42f, 0.88f, 0.86f, 0.82f);
            addLocalBox(mb, b, w * 0.36f, h * 0.45f, -d * 0.34f, 0.42f, h - 0.8f, 0.42f, 0.88f, 0.86f, 0.82f);
            addLocalBox(mb, b, -w * 0.36f, h * 0.45f, d * 0.34f, 0.42f, h - 0.8f, 0.42f, 0.88f, 0.86f, 0.82f);
            addLocalBox(mb, b, w * 0.36f, h * 0.45f, d * 0.34f, 0.42f, h - 0.8f, 0.42f, 0.88f, 0.86f, 0.82f);
            addLocalBox(mb, b, -2.0f, 0.95f, 0f, 0.9f, 1.85f, 0.65f, 0.92f, 0.36f, 0.08f);
            addLocalBox(mb, b, 2.0f, 0.95f, 0f, 0.9f, 1.85f, 0.65f, 0.92f, 0.36f, 0.08f);
            return;
        }
        if (b.kind == VillageLayout.BLD_MANDIR) {
            mb.addBoxRotY(x, y + 0.4f, z, w, 0.8f, d, yaw, 0.95f, 0.92f, 0.86f);
            mb.addBoxRotY(x, y + 2.4f, z, w * 0.68f, 3.2f, d * 0.66f, yaw, 0.95f, 0.92f, 0.86f);
            mb.addBoxRotY(x, y + 4.5f, z, 4.0f, 1.2f, 4.0f, yaw, 0.92f, 0.48f, 0.14f);
            mb.addBoxRotY(x, y + 5.7f, z, 3.0f, 1.3f, 3.0f, yaw, 0.95f, 0.92f, 0.86f);
            mb.addBoxRotY(x, y + 6.9f, z, 2.0f, 1.2f, 2.0f, yaw, 0.92f, 0.48f, 0.14f);
            mb.addBoxRotY(x, y + 7.9f, z, 1.1f, 1.0f, 1.1f, yaw, 0.92f, 0.48f, 0.14f);
            mb.addSphere(x, y + 8.7f, z, 0.32f, 0.44f, 0.32f, 5, 8, 0.95f, 0.76f, 0.18f);
            return;
        }
        if (b.kind == VillageLayout.BLD_CHAI) {
            mb.addBoxRotY(x, y + 0.14f, z, w, 0.28f, d, yaw, 0.64f, 0.31f, 0.20f);
            addLocalBox(mb, b, 0f, h * 0.5f, -d * 0.42f, w, h, 0.32f, 0.88f, 0.84f, 0.76f);
            addLocalBox(mb, b, 0f, 0.7f, d * 0.2f, w * 0.85f, 0.88f, 0.85f, 0.42f, 0.26f, 0.14f);
            addLocalBox(mb, b, 0f, h + 0.1f, 0.2f, w + 0.6f, 0.22f, d + 1.1f, 0.84f, 0.22f, 0.14f);
            return;
        }
        if (b.kind == VillageLayout.BLD_WORKSHOP) {
            mb.addBoxRotY(x, y + h * 0.5f, z, w, h, d * 0.85f, yaw, 0.62f, 0.30f, 0.20f);
            addLocalBox(mb, b, 0f, h + 0.18f, 0.2f, w + 0.8f, 0.28f, d + 0.9f, 0.56f, 0.60f, 0.64f);
            addLocalBox(mb, b, 0f, h - 0.35f, d * 0.44f, w * 0.85f, 0.82f, 0.24f, 0.14f, 0.46f, 0.22f);
            return;
        }

        float wr = 0.76f, wg = 0.46f, wb = 0.34f; // Terracotta
        if (b.kind == VillageLayout.BLD_PASTEL_BLUE) { wr = 0.56f; wg = 0.75f; wb = 0.84f; }
        else if (b.kind == VillageLayout.BLD_CREAM) { wr = 0.91f; wg = 0.86f; wb = 0.75f; }
        else if (b.kind == VillageLayout.BLD_OCHRE) { wr = 0.86f; wg = 0.68f; wb = 0.38f; }
        else if (b.kind == VillageLayout.BLD_KIRANA) { wr = 0.85f; wg = 0.82f; wb = 0.74f; }
        else if (b.kind == VillageLayout.BLD_SCHOOL) { wr = 0.94f; wg = 0.90f; wb = 0.78f; }

        mb.addBoxRotY(x, y + 0.22f, z, w + 0.4f, 0.44f, d + 0.6f, yaw, 0.62f, 0.31f, 0.20f);
        mb.addBoxRotY(x, y + h * 0.5f + 0.2f, z, w, h, d, yaw, wr, wg, wb);
        // Parapet rim
        addLocalBox(mb, b, 0f, h + 0.52f, d * 0.5f - 0.16f, w, 0.64f, 0.30f, 0.88f, 0.84f, 0.76f);
        addLocalBox(mb, b, 0f, h + 0.52f, -d * 0.5f + 0.16f, w, 0.64f, 0.30f, 0.88f, 0.84f, 0.76f);
        // Door, chhajja & windows
        addLocalBox(mb, b, 0f, 1.45f, d * 0.5f + 0.08f, 1.35f, 2.2f, 0.14f, 0.36f, 0.22f, 0.12f);
        addLocalBox(mb, b, 0f, 2.8f, d * 0.5f + 0.5f, w * 0.8f, 0.16f, 1.0f, 0.88f, 0.84f, 0.76f);
        addLocalBox(mb, b, -w * 0.28f, 1.9f, d * 0.5f + 0.08f, 1.05f, 1.0f, 0.12f, 0.12f, 0.18f, 0.24f);
        addLocalBox(mb, b, w * 0.28f, 1.9f, d * 0.5f + 0.08f, 1.05f, 1.0f, 0.12f, 0.12f, 0.18f, 0.24f);
        if (b.kind == VillageLayout.BLD_KIRANA) {
            addLocalBox(mb, b, 0f, 2.6f, d * 0.5f + 0.95f, w * 0.9f, 0.14f, 1.7f, 0.84f, 0.22f, 0.14f);
            addLocalBox(mb, b, 0f, 3.6f, d * 0.5f + 0.18f, w * 0.72f, 0.85f, 0.18f, 0.84f, 0.22f, 0.14f);
        }
        if (b.hasTank) {
            float rad = (float) Math.toRadians(yaw);
            float lx = -w * 0.26f, lz = -d * 0.22f;
            float tx = x + lx * (float) Math.cos(rad) + lz * (float) Math.sin(rad);
            float tz = z - lx * (float) Math.sin(rad) + lz * (float) Math.cos(rad);
            mb.addCylinder(tx, y + h + 0.95f, tz, 0.55f, 1.25f, 8, 0.10f, 0.44f, 0.82f); // Blue Sintex tank
        }
    }

    private void addLocalBox(MeshBuilder mb, VillageLayout.Building b, float lx, float ly, float lz,
                             float sx, float sy, float sz, float r, float g, float bl) {
        float rad = (float) Math.toRadians(b.yawDeg);
        float cos = (float) Math.cos(rad), sin = (float) Math.sin(rad);
        float wx = b.x + lx * cos + lz * sin;
        float wz = b.z - lx * sin + lz * cos;
        mb.addBoxRotY(wx, b.y + ly, wz, sx, sy, sz, b.yawDeg, r, g, bl);
    }

    private void addTree(MeshBuilder mb, VillageLayout.Tree t) {
        float s = t.scale;
        if (t.kind == VillageLayout.TREE_PALM) {
            mb.addCylinder(t.x, t.y + 3.6f * s, t.z, 0.22f * s, 7.2f * s, 6, 0.36f, 0.27f, 0.19f);
            for (int i = 0; i < 6; i++) {
                float a = i * 60f + t.yawDeg;
                float ar = (float) Math.toRadians(a);
                mb.addBoxTransform(t.x + (float) Math.sin(ar) * 1.4f * s, t.y + 7.1f * s, t.z + (float) Math.cos(ar) * 1.4f * s,
                        0.65f * s, 0.14f * s, 3.0f * s, a, 24f, 0.26f, 0.48f, 0.18f);
            }
        } else {
            float th = (t.kind == VillageLayout.TREE_BANYAN ? 2.6f : 2.3f) * s;
            float tr = (t.kind == VillageLayout.TREE_BANYAN ? 0.58f : 0.29f) * s;
            mb.addCylinder(t.x, t.y + th, t.z, tr, th * 2f, 6, 0.34f, 0.24f, 0.17f);
            float cr = (t.kind == VillageLayout.TREE_BANYAN ? 3.2f : (t.kind == VillageLayout.TREE_MANGO ? 2.0f : 2.3f)) * s;
            float lr = t.kind == VillageLayout.TREE_MANGO ? 0.20f : 0.24f;
            float lg = t.kind == VillageLayout.TREE_MANGO ? 0.42f : 0.45f;
            mb.addSphere(t.x, t.y + th * 2f + 0.7f * s, t.z, cr, cr * 0.62f, cr, 4, 8, lr, lg, 0.16f);
        }
    }

    private void addProp(MeshBuilder mb, VillageLayout.Prop p) {
        if ("StreetLight".equals(p.kind)) {
            mb.addBox(p.x, p.y + 3.1f, p.z, 0.18f, 6.2f, 0.18f, 0.32f, 0.34f, 0.36f);
            float ar = (float) Math.toRadians(p.yawDeg);
            mb.addBoxRotY(p.x + (float) Math.sin(ar) * 0.8f, p.y + 6.1f, p.z + (float) Math.cos(ar) * 0.8f, 0.14f, 0.14f, 1.6f, p.yawDeg, 0.32f, 0.34f, 0.36f);
        } else if ("ElectricPole".equals(p.kind)) {
            mb.addBox(p.x, p.y + 3.6f, p.z, 0.24f, 7.2f, 0.24f, 0.58f, 0.57f, 0.54f);
            mb.addBoxRotY(p.x, p.y + 6.6f, p.z, 1.9f, 0.14f, 0.14f, p.yawDeg, 0.58f, 0.57f, 0.54f);
        } else if ("RoadSign".equals(p.kind)) {
            mb.addBox(p.x, p.y + 1.4f, p.z, 0.12f, 2.8f, 0.12f, 0.35f, 0.35f, 0.38f);
            mb.addBoxRotY(p.x, p.y + 2.6f, p.z, 1.5f, 0.85f, 0.08f, p.yawDeg, 0.08f, 0.44f, 0.22f);
        } else if ("Milestone".equals(p.kind)) {
            mb.addBoxRotY(p.x, p.y + 0.38f, p.z, 0.62f, 0.76f, 0.32f, p.yawDeg, 0.92f, 0.92f, 0.88f);
            mb.addBoxRotY(p.x, p.y + 0.88f, p.z, 0.62f, 0.28f, 0.32f, p.yawDeg, 0.94f, 0.72f, 0.10f);
        } else if ("Boulder".equals(p.kind)) {
            mb.addSphere(p.x, p.y + 0.35f * p.scale, p.z, 0.85f * p.scale, 0.55f * p.scale, 0.72f * p.scale, 4, 6, 0.48f, 0.44f, 0.38f);
        } else {
            mb.addSphere(p.x, p.y + 0.42f * p.scale, p.z, 0.78f * p.scale, 0.55f * p.scale, 0.72f * p.scale, 3, 6, 0.24f, 0.42f, 0.16f);
        }
    }

    private MeshBuilder.GpuMesh buildLampBulbsMesh() {
        MeshBuilder mb = new MeshBuilder();
        for (VillageLayout.Prop p : state.layout.props) {
            if ("StreetLight".equals(p.kind)) {
                float ar = (float) Math.toRadians(p.yawDeg);
                mb.addBoxRotY(p.x + (float) Math.sin(ar) * 1.45f, p.y + 5.98f, p.z + (float) Math.cos(ar) * 1.45f,
                        0.34f, 0.16f, 0.50f, p.yawDeg, 1.0f, 0.90f, 0.64f);
            }
        }
        return mb.uploadToGpu();
    }

    private MeshBuilder.GpuMesh buildRiverWaterMesh() {
        MeshBuilder mb = new MeshBuilder();
        int segs = 40;
        float half = WorldTerrainMath.WORLD_HALF_SIZE;
        float w = WorldTerrainMath.RIVER_HALF_WIDTH * 2.25f;
        for (int i = 0; i < segs; i++) {
            float x0 = WorldTerrainMath.lerp(-half, half, (float) i / segs);
            float x1 = WorldTerrainMath.lerp(-half, half, (float) (i + 1) / segs);
            float cz0 = WorldTerrainMath.getRiverCenterZ(x0);
            float cz1 = WorldTerrainMath.getRiverCenterZ(x1);
            mb.addQuadFlat(
                    x0, WorldTerrainMath.WATER_LEVEL_Y, cz0 - w * 0.5f,
                    x0, WorldTerrainMath.WATER_LEVEL_Y, cz0 + w * 0.5f,
                    x1, WorldTerrainMath.WATER_LEVEL_Y, cz1 + w * 0.5f,
                    x1, WorldTerrainMath.WATER_LEVEL_Y, cz1 - w * 0.5f,
                    0.12f, 0.42f, 0.54f);
        }
        return mb.uploadToGpu();
    }

    private static float[] biomeColor(int biome, float y, int alt) {
        float jitter = alt == 0 ? 1.0f : 0.96f;
        switch (biome) {
            case WorldTerrainMath.BIOME_VILLAGE: return new float[]{0.56f * jitter, 0.46f * jitter, 0.33f * jitter};
            case WorldTerrainMath.BIOME_RIVER: return new float[]{0.60f * jitter, 0.52f * jitter, 0.38f * jitter};
            case WorldTerrainMath.BIOME_FARM: return new float[]{0.38f * jitter, 0.28f * jitter, 0.18f * jitter};
            case WorldTerrainMath.BIOME_HILL:
                float t = WorldTerrainMath.clamp01((y - 4f) / 14f);
                return new float[]{
                        WorldTerrainMath.lerp(0.42f, 0.50f, t) * jitter,
                        WorldTerrainMath.lerp(0.46f, 0.43f, t) * jitter,
                        WorldTerrainMath.lerp(0.24f, 0.36f, t) * jitter};
            default: return new float[]{0.30f * jitter, 0.46f * jitter, 0.20f * jitter};
        }
    }
}
