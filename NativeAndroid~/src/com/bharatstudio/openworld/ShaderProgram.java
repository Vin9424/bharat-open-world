package com.bharatstudio.openworld;

import android.opengl.GLES20;

/**
 * Hardware-accelerated OpenGL ES 2.0/3.0 GLSL shader supporting directional sun,
 * hemisphere ambient, exponential fog, Blinn-Phong sheen, and emissive lamp/brake glow.
 */
public final class ShaderProgram {
    private static final String VERT_SRC =
            "uniform mat4 uMVP;\n" +
            "uniform mat4 uModel;\n" +
            "attribute vec3 aPos;\n" +
            "attribute vec3 aNorm;\n" +
            "attribute vec3 aCol;\n" +
            "varying vec3 vWorldPos;\n" +
            "varying vec3 vNormal;\n" +
            "varying vec3 vColor;\n" +
            "void main() {\n" +
            "  vec4 wp = uModel * vec4(aPos, 1.0);\n" +
            "  vWorldPos = wp.xyz;\n" +
            "  vNormal = mat3(uModel) * aNorm;\n" +
            "  vColor = aCol;\n" +
            "  gl_Position = uMVP * vec4(aPos, 1.0);\n" +
            "}\n";

    private static final String FRAG_SRC =
            "precision mediump float;\n" +
            "uniform vec3 uSunDir;\n" +
            "uniform vec3 uSunColor;\n" +
            "uniform vec3 uAmbientSky;\n" +
            "uniform vec3 uAmbientGround;\n" +
            "uniform vec3 uFogColor;\n" +
            "uniform float uFogDensity;\n" +
            "uniform vec3 uCamPos;\n" +
            "uniform float uEmission;\n" +
            "uniform float uAlpha;\n" +
            "varying vec3 vWorldPos;\n" +
            "varying vec3 vNormal;\n" +
            "varying vec3 vColor;\n" +
            "void main() {\n" +
            "  vec3 n = normalize(vNormal);\n" +
            "  float ndl = max(dot(n, uSunDir), 0.0);\n" +
            "  float hemi = n.y * 0.5 + 0.5;\n" +
            "  vec3 ambient = mix(uAmbientGround, uAmbientSky, hemi);\n" +
            "  vec3 viewDir = normalize(uCamPos - vWorldPos);\n" +
            "  vec3 halfVec = normalize(uSunDir + viewDir);\n" +
            "  float spec = pow(max(dot(n, halfVec), 0.0), 18.0) * ndl * 0.16;\n" +
            "  vec3 lit = vColor * (ambient + uSunColor * ndl * 0.92 + vec3(uEmission)) + uSunColor * spec;\n" +
            "  float dist = length(vWorldPos - uCamPos);\n" +
            "  float fog = 1.0 - exp(-pow(dist * uFogDensity, 2.0));\n" +
            "  vec3 finalCol = mix(lit, uFogColor, clamp(fog, 0.0, 1.0));\n" +
            "  gl_FragColor = vec4(finalCol, uAlpha);\n" +
            "}\n";

    public final int programId;
    public final int uMVP, uModel, uSunDir, uSunColor, uAmbientSky, uAmbientGround, uFogColor, uFogDensity, uCamPos, uEmission, uAlpha;
    public final int aPos, aNorm, aCol;

    public ShaderProgram() {
        int vs = compile(GLES20.GL_VERTEX_SHADER, VERT_SRC);
        int fs = compile(GLES20.GL_FRAGMENT_SHADER, FRAG_SRC);
        programId = GLES20.glCreateProgram();
        GLES20.glAttachShader(programId, vs);
        GLES20.glAttachShader(programId, fs);
        GLES20.glLinkProgram(programId);

        int[] link = new int[1];
        GLES20.glGetProgramiv(programId, GLES20.GL_LINK_STATUS, link, 0);
        if (link[0] == 0) {
            throw new RuntimeException("Shader link failed: " + GLES20.glGetProgramInfoLog(programId));
        }

        uMVP = GLES20.glGetUniformLocation(programId, "uMVP");
        uModel = GLES20.glGetUniformLocation(programId, "uModel");
        uSunDir = GLES20.glGetUniformLocation(programId, "uSunDir");
        uSunColor = GLES20.glGetUniformLocation(programId, "uSunColor");
        uAmbientSky = GLES20.glGetUniformLocation(programId, "uAmbientSky");
        uAmbientGround = GLES20.glGetUniformLocation(programId, "uAmbientGround");
        uFogColor = GLES20.glGetUniformLocation(programId, "uFogColor");
        uFogDensity = GLES20.glGetUniformLocation(programId, "uFogDensity");
        uCamPos = GLES20.glGetUniformLocation(programId, "uCamPos");
        uEmission = GLES20.glGetUniformLocation(programId, "uEmission");
        uAlpha = GLES20.glGetUniformLocation(programId, "uAlpha");

        aPos = GLES20.glGetAttribLocation(programId, "aPos");
        aNorm = GLES20.glGetAttribLocation(programId, "aNorm");
        aCol = GLES20.glGetAttribLocation(programId, "aCol");
    }

    private static int compile(int type, String src) {
        int s = GLES20.glCreateShader(type);
        GLES20.glShaderSource(s, src);
        GLES20.glCompileShader(s);
        int[] ok = new int[1];
        GLES20.glGetShaderiv(s, GLES20.GL_COMPILE_STATUS, ok, 0);
        if (ok[0] == 0) {
            throw new RuntimeException("Shader compile failed: " + GLES20.glGetShaderInfoLog(s));
        }
        return s;
    }
}
