package com.bharatstudio.openworld;

import android.media.AudioAttributes;
import android.media.AudioFormat;
import android.media.AudioTrack;

/**
 * Lightweight low-latency PCM audio synthesizer running on a background thread:
 * engine hum modulated by vehicle RPM, dual-tone Indian car horn, footsteps, landing, and door clunk.
 */
public final class GameAudioEngine {
    private static final int SAMPLE_RATE = 22050;
    private final GameState state;
    private volatile boolean running;
    private Thread thread;

    private float enginePhase = 0f;
    private float hornPhaseA = 0f;
    private float hornPhaseB = 0f;
    private int stepSamplesLeft = 0;
    private int landSamplesLeft = 0;
    private int doorSamplesLeft = 0;

    public GameAudioEngine(GameState state) {
        this.state = state;
    }

    public synchronized void start() {
        if (running) return;
        running = true;
        thread = new Thread(this::loop, "BharatAudio");
        thread.setPriority(Thread.NORM_PRIORITY + 1);
        thread.start();
    }

    public synchronized void stop() {
        running = false;
        if (thread != null) {
            try {
                thread.join(300);
            } catch (InterruptedException ignored) {}
            thread = null;
        }
    }

    private void loop() {
        int bufSamples = 512;
        int minBytes = AudioTrack.getMinBufferSize(SAMPLE_RATE, AudioFormat.CHANNEL_OUT_MONO, AudioFormat.ENCODING_PCM_16BIT);
        int byteSize = Math.max(minBytes, bufSamples * 2);

        AudioTrack track;
        try {
            track = new AudioTrack.Builder()
                    .setAudioAttributes(new AudioAttributes.Builder()
                            .setUsage(AudioAttributes.USAGE_GAME)
                            .setContentType(AudioAttributes.CONTENT_TYPE_SONIFICATION)
                            .build())
                    .setAudioFormat(new AudioFormat.Builder()
                            .setSampleRate(SAMPLE_RATE)
                            .setEncoding(AudioFormat.ENCODING_PCM_16BIT)
                            .setChannelMask(AudioFormat.CHANNEL_OUT_MONO)
                            .build())
                    .setBufferSizeInBytes(byteSize)
                    .setTransferMode(AudioTrack.MODE_STREAM)
                    .build();
            track.play();
        } catch (Throwable t) {
            return;
        }

        short[] pcm = new short[bufSamples];
        while (running) {
            if (state.eventFootstep) { state.eventFootstep = false; stepSamplesLeft = (int) (SAMPLE_RATE * 0.09f); }
            if (state.eventLand) { state.eventLand = false; landSamplesLeft = (int) (SAMPLE_RATE * 0.16f); }
            if (state.eventDoor) { state.eventDoor = false; doorSamplesLeft = (int) (SAMPLE_RATE * 0.18f); }

            boolean muted = state.audioMuted || state.paused;
            boolean driving = state.mode == GameState.MODE_IN_VEHICLE;
            float engFreq = 48f + state.vNormRpm * 86f;
            float engVol = (driving && !muted) ? (0.14f + state.vNormRpm * 0.16f) : 0f;
            float hornVol = (driving && state.vHornActive && !muted) ? 0.22f : 0f;

            for (int i = 0; i < bufSamples; i++) {
                float s = 0f;
                if (engVol > 0.001f) {
                    enginePhase += (float) (2.0 * Math.PI * engFreq / SAMPLE_RATE);
                    if (enginePhase > 62.83f) enginePhase -= 62.83f;
                    s += ((float) Math.sin(enginePhase) * 0.55f + (float) Math.sin(enginePhase * 2f) * 0.30f + (float) Math.sin(enginePhase * 3f) * 0.15f) * engVol;
                }
                if (hornVol > 0.001f) {
                    hornPhaseA += (float) (2.0 * Math.PI * 415f / SAMPLE_RATE);
                    hornPhaseB += (float) (2.0 * Math.PI * 520f / SAMPLE_RATE);
                    s += ((float) Math.sin(hornPhaseA) + (float) Math.sin(hornPhaseB)) * 0.5f * hornVol;
                }
                if (stepSamplesLeft > 0 && !muted) {
                    float t = stepSamplesLeft / (float) (SAMPLE_RATE * 0.09f);
                    s += (float) Math.sin(stepSamplesLeft * 0.04f) * t * 0.20f;
                    stepSamplesLeft--;
                }
                if (landSamplesLeft > 0 && !muted) {
                    float t = landSamplesLeft / (float) (SAMPLE_RATE * 0.16f);
                    s += (float) Math.sin(landSamplesLeft * 0.025f) * t * 0.32f;
                    landSamplesLeft--;
                }
                if (doorSamplesLeft > 0 && !muted) {
                    float t = doorSamplesLeft / (float) (SAMPLE_RATE * 0.18f);
                    s += (float) Math.sin(doorSamplesLeft * 0.032f) * t * 0.35f;
                    doorSamplesLeft--;
                }
                if (s > 1f) s = 1f;
                else if (s < -1f) s = -1f;
                pcm[i] = (short) (s * 32000f);
            }
            track.write(pcm, 0, bufSamples);
        }

        try {
            track.stop();
            track.release();
        } catch (Throwable ignored) {}
    }
}
