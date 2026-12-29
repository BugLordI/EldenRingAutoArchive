/*
 * Copyright (c) 2023-2026 BugZhang(BugLordl). All rights reserved.
 * Licensed under the Apache License(Version 2.0). See LICENSE file in the project root for full license information.
 * Version: v1.0.0
 * Author:  BugZhang(BugLordl)
 * Url:     https://github.com/BugLordI/EldenRingAutoArchive
 */
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media.Imaging;
using Media = System.Windows.Media;

namespace AutoArchivePlus.WindowTools
{
    internal static class ProjectIcon
    {
        private static readonly BitmapImage defaultIcon = new(new Uri("pack://application:,,,/Resources/img/default-project.png"));
        private static readonly string[] tileColors = ["#735AD8", "#387BC5", "#5754D6", "#AC602C", "#B24873", "#29789A", "#128375"];

        public static string Extract(string executable, string projectId)
        {
            try
            {
                using Icon icon = Icon.ExtractIcon(executable, 0, 100);
                if (icon == null)
                {
                    return null;
                }

                Directory.CreateDirectory(App.ICON_PATH);
                string path = Path.Combine(App.ICON_PATH, projectId + ".png");
                using Bitmap bitmap = icon.ToBitmap();
                bitmap.Save(path, ImageFormat.Png);
                return path;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or ExternalException)
            {
                return null;
            }
        }

        public static Media.ImageSource ForGame(string path, string name)
        {
            var image = Load(path);
            if (image != defaultIcon || string.IsNullOrEmpty(name))
            {
                return image;
            }

            var color = (Media.Color)Media.ColorConverter.ConvertFromString(tileColors[name[0] % tileColors.Length]);
            var label = new Media.FormattedText(StringInfo.GetNextTextElement(name).ToUpperInvariant(),
                CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
                new Media.Typeface(new Media.FontFamily("Microsoft YaHei UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal),
                31, Media.Brushes.White, 1);
            var tile = new Media.DrawingGroup();
            using (var context = tile.Open())
            {
                var tint = Media.Color.FromArgb(34, color.R, color.G, color.B);
                context.DrawRoundedRectangle(new Media.SolidColorBrush(tint), null, new Rect(0, 0, 60, 60), 16, 16);
                var glyph = label.BuildGeometry(new System.Windows.Point((60 - label.Width) / 2, (60 - label.Height) / 2));
                context.DrawGeometry(new Media.SolidColorBrush(color), null, glyph);
            }
            var icon = new Media.DrawingImage(tile);
            icon.Freeze();
            return icon;
        }

        public static BitmapImage Load(string path)
        {
            if (path?.StartsWith("pack://application:,,,/", StringComparison.OrdinalIgnoreCase) == true)
            {
                return new BitmapImage(new Uri(path));
            }
            if (!File.Exists(path))
            {
                return defaultIcon;
            }

            try
            {
                using var stream = File.OpenRead(path);
                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.StreamSource = stream;
                image.EndInit();
                image.Freeze();
                return image;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or FileFormatException)
            {
                return defaultIcon;
            }
        }
    }
}
