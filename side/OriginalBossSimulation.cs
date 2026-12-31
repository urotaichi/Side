using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text.Json;
using Jint;

namespace MasaoPlus
{
    internal sealed class OriginalBossSimulation
    {
        internal sealed record Drawing(string image, double x, double y, double scaleX, double scaleY);
        internal sealed record Shot(int x, int y, int code, int method, int vx, int vy);
        internal sealed record Frame(Drawing draw, Shot[] shots);

        private readonly Engine engine;

        internal OriginalBossSimulation(Dictionary<string, string> parameters, Point position,
            Point player, Size map, Size screen)
        {
            var config = new
            {
                parameters,
                x = position.X,
                y = position.Y,
                playerX = player.X,
                playerY = player.Y,
                mapWidth = map.Width,
                mapHeight = map.Height,
                screenWidth = screen.Width,
                screenHeight = screen.Height
            };
            engine = new Engine(options => options.TimeoutInterval(TimeSpan.FromMilliseconds(500))
                .MaxStatements(200000).LimitMemory(64_000_000).LimitRecursion(100));
            using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("MasaoPlus.OriginalBossSimulation.js")
                ?? throw new InvalidOperationException("Original boss preview script is missing.");
            using StreamReader reader = new(stream);
            engine.Execute("const previewConfig = " + JsonSerializer.Serialize(config) + ";\n" + reader.ReadToEnd());
            using Stream gameStream = Assembly.GetExecutingAssembly().GetManifestResourceStream("MasaoPlus.PreviewMasaoKani2.js")
                ?? throw new InvalidOperationException("Original boss runtime script is missing.");
            using StreamReader gameReader = new(gameStream);
            engine.Execute(gameReader.ReadToEnd());
            engine.Invoke("previewInit");
        }

        internal Frame Step()
        {
            string json = engine.Invoke("previewStep").AsString();
            return JsonSerializer.Deserialize<Frame>(json)
                ?? throw new InvalidOperationException("Original boss preview returned no frame.");
        }
    }
}
