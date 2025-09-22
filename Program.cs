using System;
using System.Media;
using System.Threading;

namespace SpeakerKeepAlive
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("Speaker Keep Alive - Starting...");
            Console.WriteLine("This app will play inaudible sounds every 30 seconds to keep your BLE speaker active.");
            Console.WriteLine("Press Ctrl+C to exit.");

            while (true)
            {
                try
                {
                    PlayInaudibleSound();
                    Console.WriteLine($"{DateTime.Now:HH:mm:ss} - Inaudible sound played");
                    Thread.Sleep(30000); // Wait 30 seconds
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error: {ex.Message}");
                    Thread.Sleep(5000); // Wait 5 seconds before retrying
                }
            }
        }

        static void PlayInaudibleSound()
        {
            // Generate a very low volume, high frequency sound (near ultrasonic range)
            // Duration: 100ms, Frequency: 18000Hz (near upper limit of human hearing)
            const int sampleRate = 44100;
            const int duration = 100; // milliseconds
            const double frequency = 18000; // Hz
            const double amplitude = 0.01; // Very low volume (1% of max)

            int sampleCount = (int)(sampleRate * duration / 1000.0);
            byte[] wavData = GenerateWaveData(sampleCount, frequency, amplitude, sampleRate);

            // Create a temporary WAV file and play it
            string tempFile = System.IO.Path.GetTempFileName() + ".wav";
            System.IO.File.WriteAllBytes(tempFile, wavData);

            using (var player = new SoundPlayer(tempFile))
            {
                player.PlaySync();
            }

            // Clean up temporary file
            try
            {
                System.IO.File.Delete(tempFile);
            }
            catch
            {
                // Ignore cleanup errors
            }
        }

        static byte[] GenerateWaveData(int sampleCount, double frequency, double amplitude, int sampleRate)
        {
            // WAV file header (44 bytes)
            var header = new byte[]
            {
                // RIFF header
                0x52, 0x49, 0x46, 0x46, // "RIFF"
                0x00, 0x00, 0x00, 0x00, // File size (will be filled later)
                0x57, 0x41, 0x56, 0x45, // "WAVE"

                // Format chunk
                0x66, 0x6D, 0x74, 0x20, // "fmt "
                0x10, 0x00, 0x00, 0x00, // Chunk size (16)
                0x01, 0x00,             // Audio format (PCM)
                0x01, 0x00,             // Number of channels (mono)
                0x44, 0xAC, 0x00, 0x00, // Sample rate (44100)
                0x88, 0x58, 0x01, 0x00, // Byte rate
                0x02, 0x00,             // Block align
                0x10, 0x00,             // Bits per sample (16)

                // Data chunk
                0x64, 0x61, 0x74, 0x61, // "data"
                0x00, 0x00, 0x00, 0x00  // Data size (will be filled later)
            };

            // Generate sine wave data
            var samples = new short[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                double time = (double)i / sampleRate;
                double wave = Math.Sin(2 * Math.PI * frequency * time);
                samples[i] = (short)(wave * amplitude * short.MaxValue);
            }

            // Convert samples to byte array
            var sampleBytes = new byte[samples.Length * 2];
            for (int i = 0; i < samples.Length; i++)
            {
                var bytes = BitConverter.GetBytes(samples[i]);
                sampleBytes[i * 2] = bytes[0];
                sampleBytes[i * 2 + 1] = bytes[1];
            }

            // Update header with correct sizes
            int dataSize = sampleBytes.Length;
            int fileSize = 36 + dataSize;

            // File size in header (bytes 4-7)
            var fileSizeBytes = BitConverter.GetBytes(fileSize);
            header[4] = fileSizeBytes[0];
            header[5] = fileSizeBytes[1];
            header[6] = fileSizeBytes[2];
            header[7] = fileSizeBytes[3];

            // Data size in header (bytes 40-43)
            var dataSizeBytes = BitConverter.GetBytes(dataSize);
            header[40] = dataSizeBytes[0];
            header[41] = dataSizeBytes[1];
            header[42] = dataSizeBytes[2];
            header[43] = dataSizeBytes[3];

            // Combine header and data
            var result = new byte[header.Length + sampleBytes.Length];
            Array.Copy(header, 0, result, 0, header.Length);
            Array.Copy(sampleBytes, 0, result, header.Length, sampleBytes.Length);

            return result;
        }
    }
}