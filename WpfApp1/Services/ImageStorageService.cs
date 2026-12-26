
using Microsoft.Win32;
using System;
using System.IO;
using System.Windows.Media.Imaging;

namespace WpfApp1.Services
{
    public static class ImageStorageService
    {
        private static readonly string ImagesRoot =
            Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "WpfApp1",
                "Images");

        public static string? SelectImage()
        {
            var dialog = new OpenFileDialog
            {
                Title = "Виберіть фотографію",
                Filter = "Зображення (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp",
                Multiselect = false
            };

            return dialog.ShowDialog() == true
                ? dialog.FileName
                : null;
        }

        public static string SaveImage(
            string sourcePath,
            string category)
        {
            string extension =
                Path.GetExtension(sourcePath).ToLowerInvariant();

            if (extension != ".jpg" &&
                extension != ".jpeg" &&
                extension != ".png" &&
                extension != ".bmp")
            {
                throw new InvalidOperationException(
                    "Непідтримуваний формат зображення.");
            }

            string folder = Path.Combine(ImagesRoot, category);

            Directory.CreateDirectory(folder);

            string fileName =
                Guid.NewGuid().ToString("N") + extension;

            string destinationPath =
                Path.Combine(folder, fileName);

            File.Copy(sourcePath, destinationPath, true);

            return destinationPath;
        }

        public static BitmapImage? LoadImage(string? imagePath)
        {
            if (string.IsNullOrWhiteSpace(imagePath) ||
                !File.Exists(imagePath))
            {
                return null;
            }

            var image = new BitmapImage();

            using (var stream = new FileStream(
                imagePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read))
            {
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.StreamSource = stream;
                image.EndInit();
            }

            image.Freeze();

            return image;
        }
    }
}
