package com.bharatstudio.openworld;

import android.opengl.GLES20;
import java.nio.ByteBuffer;
import java.nio.ByteOrder;
import java.nio.FloatBuffer;
import java.util.Arrays;

/**
 * Fast vertex-batched 3D mesh builder generating interleaved (pos, normal, color) GPU VBOs.
 * Allows rendering the entire Indian village in a single hardware draw call.
 */
public final class MeshBuilder {
    public static final int STRIDE_FLOATS = 9; // x,y,z, nx,ny,nz, r,g,b
    public static final int STRIDE_BYTES = STRIDE_FLOATS * 4;

    private float[] data = new float[16384 * STRIDE_FLOATS];
    private int vertexCount = 0;

    public static final class GpuMesh {
        public final int vboId;
        public final int vertexCount;

        public GpuMesh(int vboId, int vertexCount) {
            this.vboId = vboId;
            this.vertexCount = vertexCount;
        }
    }

    private void ensure(int extraVerts) {
        int needed = (vertexCount + extraVerts) * STRIDE_FLOATS;
        if (needed > data.length) {
            int newCap = Math.max(needed, data.length * 2);
            data = Arrays.copyOf(data, newCap);
        }
    }

    public void addVertex(float x, float y, float z, float nx, float ny, float nz, float r, float g, float b) {
        ensure(1);
        int i = vertexCount * STRIDE_FLOATS;
        data[i] = x; data[i + 1] = y; data[i + 2] = z;
        data[i + 3] = nx; data[i + 4] = ny; data[i + 5] = nz;
        data[i + 6] = r; data[i + 7] = g; data[i + 8] = b;
        vertexCount++;
    }

    public void addTri(
            float x0, float y0, float z0, float nx0, float ny0, float nz0, float r0, float g0, float b0,
            float x1, float y1, float z1, float nx1, float ny1, float nz1, float r1, float g1, float b1,
            float x2, float y2, float z2, float nx2, float ny2, float nz2, float r2, float g2, float b2) {
        addVertex(x0, y0, z0, nx0, ny0, nz0, r0, g0, b0);
        addVertex(x1, y1, z1, nx1, ny1, nz1, r1, g1, b1);
        addVertex(x2, y2, z2, nx2, ny2, nz2, r2, g2, b2);
    }

    public void addQuadFlat(
            float x0, float y0, float z0,
            float x1, float y1, float z1,
            float x2, float y2, float z2,
            float x3, float y3, float z3,
            float r, float g, float b) {
        float ux = x1 - x0, uy = y1 - y0, uz = z1 - z0;
        float vx = x2 - x0, vy = y2 - y0, vz = z2 - z0;
        float nx = uy * vz - uz * vy;
        float ny = uz * vx - ux * vz;
        float nz = ux * vy - uy * vx;
        float len = (float) Math.sqrt(nx * nx + ny * ny + nz * nz);
        if (len > 1e-6f) { nx /= len; ny /= len; nz /= len; }
        addTri(x0, y0, z0, nx, ny, nz, r, g, b,
                x1, y1, z1, nx, ny, nz, r, g, b,
                x2, y2, z2, nx, ny, nz, r, g, b);
        addTri(x0, y0, z0, nx, ny, nz, r, g, b,
                x2, y2, z2, nx, ny, nz, r, g, b,
                x3, y3, z3, nx, ny, nz, r, g, b);
    }

    public void addBox(float cx, float cy, float cz, float sx, float sy, float sz, float r, float g, float b) {
        addBoxRotY(cx, cy, cz, sx, sy, sz, 0f, r, g, b);
    }

    public void addBoxRotY(float cx, float cy, float cz, float sx, float sy, float sz, float yawDeg, float r, float g, float b) {
        addBoxTransform(cx, cy, cz, sx, sy, sz, yawDeg, 0f, r, g, b);
    }

    public void addBoxTransform(float cx, float cy, float cz, float sx, float sy, float sz, float yawDeg, float pitchDeg, float r, float g, float b) {
        float hx = sx * 0.5f, hy = sy * 0.5f, hz = sz * 0.5f;
        float yr = (float) Math.toRadians(yawDeg);
        float pr = (float) Math.toRadians(pitchDeg);
        float cyaw = (float) Math.cos(yr), syaw = (float) Math.sin(yr);
        float cp = (float) Math.cos(pr), sp = (float) Math.sin(pr);

        float[][] corners = {
                {-hx, -hy, -hz}, {hx, -hy, -hz}, {hx, hy, -hz}, {-hx, hy, -hz},
                {-hx, -hy, hz}, {hx, -hy, hz}, {hx, hy, hz}, {-hx, hy, hz}
        };
        float[][] w = new float[8][3];
        for (int i = 0; i < 8; i++) {
            float x = corners[i][0], y = corners[i][1], z = corners[i][2];
            // Pitch around X, then yaw around Y
            float py = y * cp - z * sp;
            float pz = y * sp + z * cp;
            float wx = x * cyaw + pz * syaw;
            float wz = -x * syaw + pz * cyaw;
            w[i][0] = cx + wx;
            w[i][1] = cy + py;
            w[i][2] = cz + wz;
        }
        int[][] faces = {
                {4, 5, 6, 7}, // +Z front
                {1, 0, 3, 2}, // -Z back
                {5, 1, 2, 6}, // +X right
                {0, 4, 7, 3}, // -X left
                {7, 6, 2, 3}, // +Y top
                {0, 1, 5, 4}  // -Y bottom
        };
        // Slight baked AO shade per face so village buildings read super crisp
        float[] shade = {1.0f, 0.90f, 0.95f, 0.92f, 1.06f, 0.78f};
        for (int f = 0; f < 6; f++) {
            float s = shade[f];
            float[] a = w[faces[f][0]], bb = w[faces[f][1]], c = w[faces[f][2]], d = w[faces[f][3]];
            addQuadFlat(a[0], a[1], a[2], bb[0], bb[1], bb[2], c[0], c[1], c[2], d[0], d[1], d[2],
                    Math.min(1f, r * s), Math.min(1f, g * s), Math.min(1f, b * s));
        }
    }

    public void addCylinder(float cx, float cy, float cz, float radius, float height, int segs, float r, float g, float b) {
        float hy = height * 0.5f;
        for (int i = 0; i < segs; i++) {
            float a0 = (float) (i * 2.0 * Math.PI / segs);
            float a1 = (float) ((i + 1) * 2.0 * Math.PI / segs);
            float c0 = (float) Math.cos(a0), s0 = (float) Math.sin(a0);
            float c1 = (float) Math.cos(a1), s1 = (float) Math.sin(a1);
            float x0 = cx + c0 * radius, z0 = cz + s0 * radius;
            float x1 = cx + c1 * radius, z1 = cz + s1 * radius;
            addQuadFlat(x0, cy - hy, z0, x1, cy - hy, z1, x1, cy + hy, z1, x0, cy + hy, z0, r, g, b);
            addTri(cx, cy + hy, cz, 0f, 1f, 0f, r * 1.05f, g * 1.05f, b * 1.05f,
                    x0, cy + hy, z0, 0f, 1f, 0f, r, g, b,
                    x1, cy + hy, z1, 0f, 1f, 0f, r, g, b);
        }
    }

    public void addSphere(float cx, float cy, float cz, float rx, float ry, float rz, int rings, int segs, float r, float g, float b) {
        for (int i = 0; i < rings; i++) {
            float p0 = (float) (Math.PI * i / rings - Math.PI * 0.5);
            float p1 = (float) (Math.PI * (i + 1) / rings - Math.PI * 0.5);
            float cp0 = (float) Math.cos(p0), sp0 = (float) Math.sin(p0);
            float cp1 = (float) Math.cos(p1), sp1 = (float) Math.sin(p1);
            for (int j = 0; j < segs; j++) {
                float t0 = (float) (2.0 * Math.PI * j / segs);
                float t1 = (float) (2.0 * Math.PI * (j + 1) / segs);
                float ct0 = (float) Math.cos(t0), st0 = (float) Math.sin(t0);
                float ct1 = (float) Math.cos(t1), st1 = (float) Math.sin(t1);
                float shade = 0.88f + 0.18f * (sp0 + sp1) * 0.5f;
                addQuadFlat(
                        cx + rx * cp0 * ct0, cy + ry * sp0, cz + rz * cp0 * st0,
                        cx + rx * cp0 * ct1, cy + ry * sp0, cz + rz * cp0 * st1,
                        cx + rx * cp1 * ct1, cy + ry * sp1, cz + rz * cp1 * st1,
                        cx + rx * cp1 * ct0, cy + ry * sp1, cz + rz * cp1 * st0,
                        Math.min(1f, r * shade), Math.min(1f, g * shade), Math.min(1f, b * shade));
            }
        }
    }

    public GpuMesh uploadToGpu() {
        FloatBuffer buf = ByteBuffer.allocateDirect(vertexCount * STRIDE_BYTES)
                .order(ByteOrder.nativeOrder()).asFloatBuffer();
        buf.put(data, 0, vertexCount * STRIDE_FLOATS).position(0);

        int[] vbos = new int[1];
        GLES20.glGenBuffers(1, vbos, 0);
        GLES20.glBindBuffer(GLES20.GL_ARRAY_BUFFER, vbos[0]);
        GLES20.glBufferData(GLES20.GL_ARRAY_BUFFER, vertexCount * STRIDE_BYTES, buf, GLES20.GL_STATIC_DRAW);
        GLES20.glBindBuffer(GLES20.GL_ARRAY_BUFFER, 0);
        return new GpuMesh(vbos[0], vertexCount);
    }
}
