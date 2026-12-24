package com.bharatstudio.openworld;

import android.content.Context;
import android.graphics.Bitmap;
import android.graphics.Canvas;
import android.graphics.Color;
import android.graphics.Paint;
import android.graphics.RectF;
import android.graphics.Typeface;
import android.view.MotionEvent;
import android.view.View;
import java.util.HashMap;
import java.util.Locale;
import java.util.Map;

/**
 * Pure Android Canvas multi-touch overlay: pointerId-tracked virtual joystick,
 * drag-to-look camera surface, responsive thumb buttons, cached radar minimap,
 * digital speedometer, health/stamina bars, FPS readout, and pause menu.
 */
public final class GameHudView extends View {
    private static final int ROLE_NONE = 0;
    private static final int ROLE_JOYSTICK = 1;
    private static final int ROLE_LOOK = 2;
    private static final int ROLE_BTN = 3;

    private final GameState state;
    private final Paint paint = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Paint textPaint = new Paint(Paint.ANTI_ALIAS_FLAG);
    private Bitmap minimapBmp;

    private float w, h, d; // width, height, dp scale
    private float joyCx, joyCy, joyR, joyKnobX, joyKnobY;
    private int joyPointerId = -1;

    private int lookPointerId = -1;
    private float lookLastX, lookLastY;

    private final Map<Integer, Integer> pointerRoles = new HashMap<>();
    private final Map<Integer, String> pointerButtons = new HashMap<>();

    // Cached button rects (recomputed on size change)
    private final RectF rJump = new RectF();
    private final RectF rSprint = new RectF();
    private final RectF rDrive = new RectF();
    private final RectF rSteerL = new RectF();
    private final RectF rSteerR = new RectF();
    private final RectF rGas = new RectF();
    private final RectF rBrake = new RectF();
    private final RectF rHBrake = new RectF();
    private final RectF rHorn = new RectF();
    private final RectF rLights = new RectF();
    private final RectF rExit = new RectF();
    private final RectF rPause = new RectF();
    private final RectF rMap = new RectF();
    private final RectF rPrompt = new RectF();

    // Pause menu button rects
    private final RectF rCard = new RectF();
    private final RectF rMorning = new RectF(), rNoon = new RectF(), rSunset = new RectF(), rNight = new RectF();
    private final RectF rMute = new RectF(), rRespawn = new RectF(), rResume = new RectF();

    public GameHudView(Context ctx, GameState state) {
        super(ctx);
        this.state = state;
        d = ctx.getResources().getDisplayMetrics().density;
        textPaint.setTypeface(Typeface.create(Typeface.SANS_SERIF, Typeface.BOLD));
        textPaint.setTextAlign(Paint.Align.CENTER);
        minimapBmp = buildMinimapBitmap(state.layout, 128);
        setFocusable(true);
    }

    @Override
    protected void onSizeChanged(int nw, int nh, int ow, int oh) {
        w = nw;
        h = nh;
        float s = Math.max(0.85f, Math.min(1.25f, h / (360f * d)));
        float pad = 16f * d * s;

        joyR = 54f * d * s;
        joyCx = pad + joyR + 14f * d * s;
        joyCy = h - pad - joyR - 8f * d * s;
        joyKnobX = joyCx;
        joyKnobY = joyCy;

        float bs = 52f * d * s;
        // On-foot buttons
        rJump.set(w - pad - bs * 1.15f, h - pad - bs * 1.15f, w - pad, h - pad);
        rSprint.set(rJump.left - pad * 0.7f - bs, h - pad - bs, rJump.left - pad * 0.7f, h - pad);
        rDrive.set(rJump.left - bs * 0.9f, rJump.top - pad * 0.7f - bs, rJump.right, rJump.top - pad * 0.7f);

        // Vehicle controls
        float steerS = 62f * d * s;
        rSteerL.set(pad + 6f * d * s, h - pad - steerS - 4f * d * s, pad + 6f * d * s + steerS, h - pad - 4f * d * s);
        rSteerR.set(rSteerL.right + 14f * d * s, rSteerL.top, rSteerL.right + 14f * d * s + steerS, rSteerL.bottom);

        float gasW = 62f * d * s, gasH = 92f * d * s;
        rGas.set(w - pad - gasW, h - pad - gasH, w - pad, h - pad);
        float brkS = 60f * d * s;
        rBrake.set(rGas.left - 14f * d * s - brkS, h - pad - brkS, rGas.left - 14f * d * s, h - pad);
        float sm = 46f * d * s;
        rHBrake.set(rBrake.left - 12f * d * s - sm, h - pad - sm, rBrake.left - 12f * d * s, h - pad);
        rHorn.set(rBrake.left, rBrake.top - 10f * d * s - sm, rBrake.right, rBrake.top - 10f * d * s);
        rLights.set(rHBrake.left, rHorn.top, rHBrake.right, rHorn.bottom);
        rExit.set(rGas.left, rGas.top - 10f * d * s - sm * 0.85f, rGas.right, rGas.top - 10f * d * s);

        // Top HUD
        float mapSize = 104f * d * s;
        rMap.set(pad, pad, pad + mapSize, pad + mapSize);
        rPause.set(w - pad - 68f * d * s, pad, w - pad, pad + 32f * d * s);

        float prW = 190f * d * s, prH = 38f * d * s;
        rPrompt.set(w * 0.5f - prW * 0.5f, h - pad - prH - 42f * d * s, w * 0.5f + prW * 0.5f, h - pad - 42f * d * s);

        // Pause card
        float cw = Math.min(w * 0.86f, 440f * d), ch = Math.min(h * 0.84f, 260f * d);
        rCard.set(w * 0.5f - cw * 0.5f, h * 0.5f - ch * 0.5f, w * 0.5f + cw * 0.5f, h * 0.5f + ch * 0.5f);
        float gx = 10f * d;
        float tw = (cw - 32f * d - gx * 3f) / 4f;
        float ty = rCard.top + 88f * d, th = 36f * d;
        rMorning.set(rCard.left + 16f * d, ty, rCard.left + 16f * d + tw, ty + th);
        rNoon.set(rMorning.right + gx, ty, rMorning.right + gx + tw, ty + th);
        rSunset.set(rNoon.right + gx, ty, rNoon.right + gx + tw, ty + th);
        rNight.set(rSunset.right + gx, ty, rSunset.right + gx + tw, ty + th);

        float bw = (cw - 44f * d) / 2f;
        float by1 = ty + th + 16f * d;
        rMute.set(rCard.left + 16f * d, by1, rCard.left + 16f * d + bw, by1 + 38f * d);
        rRespawn.set(rMute.right + 12f * d, by1, rMute.right + 12f * d + bw, by1 + 38f * d);
        float by2 = rCard.bottom - 54f * d;
        rResume.set(rCard.left + 32f * d, by2, rCard.right - 32f * d, by2 + 40f * d);
    }

    @Override
    protected void onDraw(Canvas c) {
        if (w <= 0f || h <= 0f) return;

        // 1. Top-left radar minimap
        paint.setColor(0xAA10151E);
        c.drawRoundRect(rMap.left - 3f * d, rMap.top - 3f * d, rMap.right + 3f * d, rMap.bottom + 3f * d, 8f * d, 8f * d, paint);
        if (minimapBmp != null) c.drawBitmap(minimapBmp, null, rMap, paint);

        // Minimap markers
        drawMapDot(c, state.vx, state.vz, 0xFFFFD629, 3.8f * d);
        drawMapDot(c, state.mode == GameState.MODE_IN_VEHICLE ? state.vx : state.px,
                state.mode == GameState.MODE_IN_VEHICLE ? state.vz : state.pz, 0xFFF27D24, 4.8f * d);

        // Health & Stamina bars below map
        float bx = rMap.left, by = rMap.bottom + 8f * d, bw = rMap.width();
        paint.setColor(0xAA10151E);
        c.drawRoundRect(bx, by, bx + bw, by + 20f * d, 4f * d, 4f * d, paint);
        paint.setColor(0xFF39CE62);
        c.drawRect(bx + 4f * d, by + 4f * d, bx + 4f * d + (bw - 8f * d) * state.pHealth, by + 9f * d, paint);
        paint.setColor(0xFFF2B638);
        c.drawRect(bx + 4f * d, by + 12f * d, bx + 4f * d + (bw - 8f * d) * state.pStamina, by + 16f * d, paint);

        // Top-right Pause, Clock & FPS chip
        drawRoundedBtn(c, rPause, "PAUSE", 0xAA10151E, 12f * d);
        int hh = (int) state.timeOfDayHours % 24;
        int mm = (int) ((state.timeOfDayHours % 1f) * 60f);
        paint.setColor(0xAA10151E);
        RectF rChip = new RectF(rPause.left - 118f * d, rPause.top, rPause.left - 8f * d, rPause.bottom);
        c.drawRoundRect(rChip, 6f * d, 6f * d, paint);
        textPaint.setColor(Color.WHITE);
        textPaint.setTextSize(11f * d);
        c.drawText(String.format(Locale.US, "%02d:%02d | %d FPS", hh, mm, Math.round(state.fpsSmoothed)),
                rChip.centerX(), rChip.centerY() + 4f * d, textPaint);

        // Toast banner
        if (state.toastTimer > 0f && state.toastMessage != null && !state.toastMessage.isEmpty()) {
            textPaint.setColor(0xFFFFF0B8);
            textPaint.setTextSize(15f * d);
            c.drawText(state.toastMessage, w * 0.5f, 32f * d, textPaint);
        }

        if (state.paused) {
            drawPauseOverlay(c);
        } else if (state.mode == GameState.MODE_ON_FOOT) {
            // Virtual Joystick
            paint.setColor(0x36FFFFFF);
            c.drawCircle(joyCx, joyCy, joyR, paint);
            paint.setColor(0x55FFFFFF);
            paint.setStyle(Paint.Style.STROKE);
            paint.setStrokeWidth(2f * d);
            c.drawCircle(joyCx, joyCy, joyR, paint);
            paint.setStyle(Paint.Style.FILL);
            paint.setColor(0xA6FFFFFF);
            c.drawCircle(joyKnobX, joyKnobY, joyR * 0.42f, paint);

            drawRoundedBtn(c, rJump, "JUMP", 0xD9F07E24, 14f * d);
            drawRoundedBtn(c, rSprint, state.input.sprintHeld ? "SPRINT" : "RUN", state.input.sprintHeld ? 0xE6F2B638 : 0x99202834, 13f * d);
            drawRoundedBtn(c, rDrive, "DRIVE", state.canEnterVehicle ? 0xE62EB05B : 0x66202834, 13f * d);

            if (state.canEnterVehicle) {
                drawRoundedBtn(c, rPrompt, "TAP TO DRIVE VILLAGE SUV", 0xE62EB05B, 13f * d);
            }
        } else {
            // Vehicle mode controls
            drawRoundedBtn(c, rSteerL, "◀", state.input.steerLeft ? 0xCC556275 : 0x991E2632, 24f * d);
            drawRoundedBtn(c, rSteerR, "▶", state.input.steerRight ? 0xCC556275 : 0x991E2632, 24f * d);
            drawRoundedBtn(c, rGas, "GAS", state.input.gasHeld ? 0xF03AD46E : 0xCC289B50, 16f * d);
            drawRoundedBtn(c, rBrake, "BRK\nREV", state.input.brakeHeld ? 0xF0F05248 : 0xCCBD3128, 12f * d);
            drawRoundedBtn(c, rHBrake, "H-BRK", state.input.handbrakeHeld ? 0xE6D8382E : 0xAA10151E, 10f * d);
            drawRoundedBtn(c, rHorn, "HORN", state.input.hornHeld ? 0xF0FFB43C : 0xCCF08424, 11f * d);
            drawRoundedBtn(c, rLights, state.vHeadlightsOn ? "ON" : "LIGHT", state.vHeadlightsOn ? 0xE6FFE066 : 0xAA10151E, 11f * d);
            drawRoundedBtn(c, rExit, "EXIT", 0xD9D4342B, 12f * d);

            // Speedometer
            float sw = 128f * d, sh = 54f * d;
            RectF rSpd = new RectF(w * 0.5f - sw * 0.5f, h - sh - 14f * d, w * 0.5f + sw * 0.5f, h - 14f * d);
            paint.setColor(0xB810151E);
            c.drawRoundRect(rSpd, 10f * d, 10f * d, paint);
            textPaint.setColor(Color.WHITE);
            textPaint.setTextSize(26f * d);
            c.drawText(String.valueOf(Math.round(state.getSpeedKmh())), rSpd.centerX() - 16f * d, rSpd.centerY() + 6f * d, textPaint);
            textPaint.setTextSize(9f * d);
            textPaint.setColor(0xFFC8D2E0);
            c.drawText("KM/H", rSpd.centerX() - 16f * d, rSpd.bottom - 7f * d, textPaint);
            textPaint.setTextSize(18f * d);
            textPaint.setColor(0xFFF2882A);
            String gear = state.vGear < 0 ? "R" : (state.vGear == 0 ? "N" : "G" + state.vGear);
            c.drawText(gear, rSpd.right - 22f * d, rSpd.centerY() + 6f * d, textPaint);
        }

        postInvalidateOnAnimation();
    }

    private void drawPauseOverlay(Canvas c) {
        paint.setColor(0xBB070B12);
        c.drawRect(0f, 0f, w, h, paint);
        paint.setColor(0xF51A222E);
        c.drawRoundRect(rCard, 12f * d, 12f * d, paint);

        textPaint.setColor(0xFFF2882A);
        textPaint.setTextSize(20f * d);
        c.drawText("BHARAT OPEN WORLD", rCard.centerX(), rCard.top + 36f * d, textPaint);
        textPaint.setColor(0xFFBAC4D2);
        textPaint.setTextSize(11f * d);
        c.drawText("Native Android OpenGL ES Vertical Slice — Indian Village", rCard.centerX(), rCard.top + 56f * d, textPaint);
        c.drawText("TIME OF DAY", rCard.centerX(), rCard.top + 80f * d, textPaint);

        drawRoundedBtn(c, rMorning, "MORNING", 0xCC2C3848, 11f * d);
        drawRoundedBtn(c, rNoon, "NOON", 0xCC2C3848, 11f * d);
        drawRoundedBtn(c, rSunset, "SUNSET", 0xCCCF6D26, 11f * d);
        drawRoundedBtn(c, rNight, "NIGHT", 0xCC1E2640, 11f * d);

        drawRoundedBtn(c, rMute, state.audioMuted ? "AUDIO: OFF" : "AUDIO: ON", 0xCC2C3848, 12f * d);
        drawRoundedBtn(c, rRespawn, "RESPAWN", 0xCCC8372E, 12f * d);
        drawRoundedBtn(c, rResume, "RESUME GAME", 0xE62EB05B, 14f * d);
    }

    private void drawRoundedBtn(Canvas c, RectF r, String label, int bg, float textSizePx) {
        paint.setColor(bg);
        c.drawRoundRect(r, 10f * d, 10f * d, paint);
        textPaint.setColor(Color.WHITE);
        textPaint.setTextSize(textSizePx);
        String[] lines = label.split("\n");
        if (lines.length == 1) {
            c.drawText(label, r.centerX(), r.centerY() + textSizePx * 0.35f, textPaint);
        } else {
            c.drawText(lines[0], r.centerX(), r.centerY() - 2f * d, textPaint);
            c.drawText(lines[1], r.centerX(), r.centerY() + textSizePx + 1f * d, textPaint);
        }
    }

    private void drawMapDot(Canvas c, float wx, float wz, int col, float radius) {
        float half = WorldTerrainMath.WORLD_HALF_SIZE;
        float nx = WorldTerrainMath.clamp(wx / half, -0.92f, 0.92f);
        float nz = WorldTerrainMath.clamp(wz / half, -0.92f, 0.92f);
        // Right-handed +Z up on radar, +X left -> flip X so map matches driving perspective.
        float mx = rMap.centerX() - nx * rMap.width() * 0.48f;
        float my = rMap.centerY() - nz * rMap.height() * 0.48f;
        paint.setColor(col);
        c.drawCircle(mx, my, radius, paint);
    }

    @Override
    public boolean onTouchEvent(MotionEvent e) {
        int action = e.getActionMasked();
        int idx = e.getActionIndex();
        int pid = e.getPointerId(idx);
        float x = e.getX(idx), y = e.getY(idx);

        if (action == MotionEvent.ACTION_DOWN || action == MotionEvent.ACTION_POINTER_DOWN) {
            if (rPause.contains(x, y) && !state.paused) {
                state.paused = true;
                return true;
            }
            if (state.paused) {
                handlePauseTap(x, y);
                return true;
            }
            if (state.mode == GameState.MODE_ON_FOOT) {
                if (rJump.contains(x, y)) { state.input.jumpQueued = true; assignBtn(pid, "JUMP"); return true; }
                if (rSprint.contains(x, y)) { state.input.sprintHeld = true; assignBtn(pid, "SPRINT"); return true; }
                if (rDrive.contains(x, y) || (state.canEnterVehicle && rPrompt.contains(x, y))) {
                    state.input.enterExitQueued = true;
                    assignBtn(pid, "DRIVE");
                    return true;
                }
                if (joyPointerId == -1 && Math.hypot(x - joyCx, y - joyCy) <= joyR * 1.45f) {
                    joyPointerId = pid;
                    pointerRoles.put(pid, ROLE_JOYSTICK);
                    updateJoystick(x, y);
                    return true;
                }
            } else {
                if (rSteerL.contains(x, y)) { state.input.steerLeft = true; assignBtn(pid, "SL"); return true; }
                if (rSteerR.contains(x, y)) { state.input.steerRight = true; assignBtn(pid, "SR"); return true; }
                if (rGas.contains(x, y)) { state.input.gasHeld = true; assignBtn(pid, "GAS"); return true; }
                if (rBrake.contains(x, y)) { state.input.brakeHeld = true; assignBtn(pid, "BRK"); return true; }
                if (rHBrake.contains(x, y)) { state.input.handbrakeHeld = true; assignBtn(pid, "HBRK"); return true; }
                if (rHorn.contains(x, y)) { state.input.hornHeld = true; assignBtn(pid, "HORN"); return true; }
                if (rLights.contains(x, y)) { state.input.headlightToggleQueued = true; assignBtn(pid, "LIGHT"); return true; }
                if (rExit.contains(x, y)) { state.input.enterExitQueued = true; assignBtn(pid, "EXIT"); return true; }
            }
            if (lookPointerId == -1) {
                lookPointerId = pid;
                lookLastX = x;
                lookLastY = y;
                pointerRoles.put(pid, ROLE_LOOK);
            }
            return true;
        }

        if (action == MotionEvent.ACTION_MOVE) {
            for (int i = 0; i < e.getPointerCount(); i++) {
                int id = e.getPointerId(i);
                Integer role = pointerRoles.get(id);
                if (role == null) continue;
                float px = e.getX(i), py = e.getY(i);
                if (role == ROLE_JOYSTICK && id == joyPointerId) {
                    updateJoystick(px, py);
                } else if (role == ROLE_LOOK && id == lookPointerId) {
                    float scale = 160f / Math.max(120f, getResources().getDisplayMetrics().xdpi);
                    state.input.addLookDelta((px - lookLastX) * scale, (py - lookLastY) * scale);
                    lookLastX = px;
                    lookLastY = py;
                }
            }
            return true;
        }

        if (action == MotionEvent.ACTION_UP || action == MotionEvent.ACTION_POINTER_UP || action == MotionEvent.ACTION_CANCEL) {
            releasePointer(pid);
            if (action == MotionEvent.ACTION_CANCEL) {
                for (Integer k : new java.util.ArrayList<>(pointerRoles.keySet())) releasePointer(k);
            }
            return true;
        }
        return true;
    }

    private void handlePauseTap(float x, float y) {
        if (rMorning.contains(x, y)) state.setTimePreset(8.2f);
        else if (rNoon.contains(x, y)) state.setTimePreset(12.5f);
        else if (rSunset.contains(x, y)) state.setTimePreset(17.7f);
        else if (rNight.contains(x, y)) state.setTimePreset(21.5f);
        else if (rMute.contains(x, y)) state.audioMuted = !state.audioMuted;
        else if (rRespawn.contains(x, y)) { state.respawn(); state.paused = false; }
        else if (rResume.contains(x, y)) state.paused = false;
    }

    private void assignBtn(int pid, String name) {
        pointerRoles.put(pid, ROLE_BTN);
        pointerButtons.put(pid, name);
    }

    private void releasePointer(int pid) {
        Integer role = pointerRoles.remove(pid);
        if (role == null) return;
        if (role == ROLE_JOYSTICK && pid == joyPointerId) {
            joyPointerId = -1;
            joyKnobX = joyCx;
            joyKnobY = joyCy;
            state.input.joyX = 0f;
            state.input.joyY = 0f;
        } else if (role == ROLE_LOOK && pid == lookPointerId) {
            lookPointerId = -1;
        } else if (role == ROLE_BTN) {
            String b = pointerButtons.remove(pid);
            if ("SPRINT".equals(b)) state.input.sprintHeld = false;
            else if ("SL".equals(b)) state.input.steerLeft = false;
            else if ("SR".equals(b)) state.input.steerRight = false;
            else if ("GAS".equals(b)) state.input.gasHeld = false;
            else if ("BRK".equals(b)) state.input.brakeHeld = false;
            else if ("HBRK".equals(b)) state.input.handbrakeHeld = false;
            else if ("HORN".equals(b)) state.input.hornHeld = false;
        }
    }

    private void updateJoystick(float tx, float ty) {
        float dx = tx - joyCx;
        float dy = -(ty - joyCy); // Up on screen = +Y forward
        float dist = (float) Math.hypot(dx, dy);
        if (dist > joyR) {
            dx = dx / dist * joyR;
            dy = dy / dist * joyR;
        }
        joyKnobX = joyCx + dx;
        joyKnobY = joyCy - dy;
        float nx = dx / joyR, ny = dy / joyR;
        float mag = (float) Math.hypot(nx, ny);
        if (mag < 0.12f) {
            state.input.joyX = 0f;
            state.input.joyY = 0f;
        } else {
            state.input.joyX = nx;
            state.input.joyY = ny;
        }
    }

    private static Bitmap buildMinimapBitmap(VillageLayout layout, int size) {
        Bitmap bmp = Bitmap.createBitmap(size, size, Bitmap.Config.ARGB_8888);
        float half = WorldTerrainMath.WORLD_HALF_SIZE;
        for (int py = 0; py < size; py++) {
            float wz = WorldTerrainMath.lerp(half, -half, (float) py / (size - 1));
            for (int px = 0; px < size; px++) {
                float wx = WorldTerrainMath.lerp(half, -half, (float) px / (size - 1));
                int biome = WorldTerrainMath.classifyBiome(wx, wz);
                int c;
                switch (biome) {
                    case WorldTerrainMath.BIOME_ASPHALT: c = 0xFF3E4046; break;
                    case WorldTerrainMath.BIOME_DIRT: c = 0xFF96734D; break;
                    case WorldTerrainMath.BIOME_RIVER: c = 0xFF2B769E; break;
                    case WorldTerrainMath.BIOME_FARM: c = 0xFFC8AC38; break;
                    case WorldTerrainMath.BIOME_HILL: c = 0xFF6B614D; break;
                    case WorldTerrainMath.BIOME_VILLAGE: c = 0xFF7B6B52; break;
                    default: c = 0xFF3E6134; break;
                }
                if (WorldTerrainMath.isOnBridge(wx, wz)) c = 0xFFD9B852;
                bmp.setPixel(px, py, c);
            }
        }
        for (VillageLayout.Building b : layout.buildings) {
            int mx = Math.round((half - b.x) / (half * 2f) * (size - 1));
            int my = Math.round((half - b.z) / (half * 2f) * (size - 1));
            for (int dy = -2; dy <= 2; dy++) {
                for (int dx = -2; dx <= 2; dx++) {
                    int tx = mx + dx, ty = my + dy;
                    if (tx >= 0 && tx < size && ty >= 0 && ty < size) bmp.setPixel(tx, ty, 0xFFECE0CE);
                }
            }
        }
        return bmp;
    }
}
