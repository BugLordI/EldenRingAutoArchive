/*
 * Copyright (c) 2023-2026 BugZhang(BugLordl). All rights reserved.
 * Licensed under the Apache License(Version 2.0). See LICENSE file in the project root for full license information.
 * Version: v1.0.0
 * Author:  BugZhang(BugLordl)
 * Url:     https://github.com/BugLordI/EldenRingAutoArchive
 */
using System;
using System.Collections.Generic;
using System.IO;

namespace AutoArchive.Tools
{
    /// <summary>
    /// 文件操作相关工具类
    /// </summary>
    public class FileUtil
    {
        private static readonly char[] invalidFileNameChars = Path.GetInvalidFileNameChars();

        /// <summary>
        /// 复制目录或其中指定的文件，保留相对路径。
        /// </summary>
        /// <param name="sourcePath">源文件夹</param>
        /// <param name="destinationPath">目标文件夹</param>
        /// <param name="isOverwrite">目标文件已存在是否覆盖</param>
        /// <param name="files">指定文件时仅复制匹配项，无匹配项时不创建空备份</param>
        /// <returns>是否复制成功</returns>
        public static bool copyDirectory(String sourcePath, String destinationPath, bool isOverwrite = true, IEnumerable<string> files = null)
        {
            try
            {
                if (!Directory.Exists(sourcePath))
                {
                    return false;
                }
                if (files != null)
                {
                    bool copied = false;
                    foreach (string file in files)
                    {
                        var target = Path.Combine(destinationPath, Path.GetRelativePath(sourcePath, file));
                        Directory.CreateDirectory(Path.GetDirectoryName(target));
                        File.Copy(file, target, isOverwrite);
                        copied = true;
                    }
                    return copied;
                }
                Directory.CreateDirectory(destinationPath);
                foreach (string file in Directory.EnumerateFiles(sourcePath))
                {
                    File.Copy(file, Path.Combine(destinationPath, Path.GetFileName(file)), isOverwrite);
                }
                foreach (string dir in Directory.EnumerateDirectories(sourcePath))
                {
                    if (!copyDirectory(dir, Path.Combine(destinationPath, Path.GetFileName(dir)), isOverwrite))
                    {
                        return false;
                    }
                }
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Console.WriteLine(ex);
                return false;
            }
        }

        public static bool IsInsideSaveFolder(string savePath, string backupPath)
        {
            string source = Path.GetFullPath(savePath).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string destination = Path.GetFullPath(backupPath).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            return destination.StartsWith(source, StringComparison.OrdinalIgnoreCase);
        }

        public static string SanitizePath(string path)
        {
            foreach (char invalidChar in invalidFileNameChars)
            {
                path = path.Replace(invalidChar, ' ');
            }
            path = path.TrimEnd(' ', '.');
            return path.Length == 0 ? "_" : path;
        }
    }
}
