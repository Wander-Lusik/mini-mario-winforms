using System;
using System.IO;
using System.Media;

namespace WindowsFormsApp1
{
    public static class GameAudio
    {
        private static readonly SoundPlayer JumpPlayer = CreateTonePlayer(520, 0.07f);
        private static readonly SoundPlayer CoinPlayer = CreateTonePlayer(980, 0.06f);
        private static readonly SoundPlayer DashPlayer = CreateTonePlayer(360, 0.08f);
        private static readonly SoundPlayer HitPlayer = CreateTonePlayer(190, 0.14f);
        private static readonly SoundPlayer WinPlayer = CreateTonePlayer(780, 0.22f);

        private static long _lastPlayMs;

        public static void PlayJump() => SafePlay(JumpPlayer, 80);
        public static void PlayCoin() => SafePlay(CoinPlayer, 50);
        public static void PlayDash() => SafePlay(DashPlayer, 120);
        public static void PlayHit() => SafePlay(HitPlayer, 140);
        public static void PlayWin() => SafePlay(WinPlayer, 200);

        private static void SafePlay(SoundPlayer player, int cooldownMs)
        {
            long now = Environment.TickCount;
            if (now - _lastPlayMs < cooldownMs) return;
            _lastPlayMs = now;
            try { player.Play(); }
            catch { }
        }

        private static SoundPlayer CreateTonePlayer(double freq, float durationSec)
        {
            const int sampleRate = 22050;
            int samples = (int)(sampleRate * durationSec);
            byte[] pcm = new byte[samples * 2];

            for (int i = 0; i < samples; i++)
            {
                double t = (double)i / sampleRate;
                double env = 1.0 - (double)i / samples;
                short val = (short)(Math.Sin(2.0 * Math.PI * freq * t) * env * 9000);
                pcm[i * 2] = (byte)(val & 0xFF);
                pcm[i * 2 + 1] = (byte)((val >> 8) & 0xFF);
            }

            using (var ms = new MemoryStream())
            using (var bw = new BinaryWriter(ms))
            {
                bw.Write(new[] { 'R', 'I', 'F', 'F' });
                bw.Write(36 + pcm.Length);
                bw.Write(new[] { 'W', 'A', 'V', 'E' });
                bw.Write(new[] { 'f', 'm', 't', ' ' });
                bw.Write(16);
                bw.Write((short)1);
                bw.Write((short)1);
                bw.Write(sampleRate);
                bw.Write(sampleRate * 2);
                bw.Write((short)2);
                bw.Write((short)16);
                bw.Write(new[] { 'd', 'a', 't', 'a' });
                bw.Write(pcm.Length);
                bw.Write(pcm);

                return new SoundPlayer(new MemoryStream(ms.ToArray()));
            }
        }
    }
}
