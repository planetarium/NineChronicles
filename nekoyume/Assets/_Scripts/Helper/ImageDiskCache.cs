using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Nekoyume.Helper
{
    /// <summary>
    /// 상점·라이브 에셋 이미지를 기기에 저장해, 게임을 켤 때마다 다시 받지 않게 한다.
    /// 같은 주소로 파일을 교체하므로, 서버가 준 ETag를 함께 저장해 쓰기 전에 바뀌었는지 물을 수 있게 한다.
    /// 파일의 첫 줄은 ETag이고 그 뒤가 이미지다.
    /// </summary>
    public sealed class ImageDiskCache
    {
        public sealed class Entry
        {
            public readonly byte[] Data;
            public readonly string ETag;

            public Entry(byte[] data, string eTag)
            {
                Data = data;
                ETag = eTag;
            }
        }

        /// <summary>이 기간 동안 쓰지 않은 파일은 지운다.</summary>
        public static readonly TimeSpan PruneAge = TimeSpan.FromDays(30);

        // 클랜 이미지처럼 외부 주소에서 받는 이미지는 저장하지 않는다.
        private static readonly string[] CacheablePaths =
        {
            "/shop/images/",
            "/live-assets/Images/",
        };

        private static readonly byte[] PngSignature = { 0x89, 0x50, 0x4E, 0x47 };
        private static readonly byte[] JpgSignature = { 0xFF, 0xD8, 0xFF };

        // 깨진 값을 요청 헤더에 넣으면 예외가 나므로 형식이 맞는 것만 쓴다.
        private static readonly Regex ETagFormat = new("^(W/)?\"[\\x21\\x23-\\x7E]+\"\\z");

        private readonly string _directory;
        private readonly Func<DateTime> _utcNow;

        public ImageDiskCache(string directory, Func<DateTime> utcNow = null)
        {
            _directory = directory;
            _utcNow = utcNow ?? (() => DateTime.UtcNow);
        }

        /// <returns>저장된 이미지와 ETag. 없거나 깨졌으면 null.</returns>
        public Entry Load(string url)
        {
            if (!IsCacheable(url))
            {
                return null;
            }

            try
            {
                var path = GetPath(url);
                if (!File.Exists(path))
                {
                    return null;
                }

                var file = File.ReadAllBytes(path);
                var eTagLength = Array.IndexOf(file, (byte)'\n');
                if (eTagLength < 0)
                {
                    return null;
                }

                var eTag = Encoding.ASCII.GetString(file, 0, eTagLength);
                var data = new byte[file.Length - eTagLength - 1];
                Buffer.BlockCopy(file, eTagLength + 1, data, 0, data.Length);
                if (!IsETag(eTag) || !IsImage(data))
                {
                    return null;
                }

                MarkAsUsed(path);
                return new Entry(data, eTag);
            }
            catch (Exception)
            {
                // 어떤 이유로든 읽지 못하면 서버에서 다시 받는다.
                return null;
            }
        }

        /// <summary>저장에 실패해도 게임 진행에는 영향이 없으므로 예외를 던지지 않는다.</summary>
        public void Save(string url, byte[] data, string eTag)
        {
            if (!IsCacheable(url) || !IsImage(data) || !IsETag(eTag))
            {
                return;
            }

            string tempPath = null;
            try
            {
                Directory.CreateDirectory(_directory);
                var path = GetPath(url);

                // 쓰다가 꺼지거나 클라이언트를 여러 개 켜도 반쪽 파일이 남지 않게, 다 쓴 뒤에 이름을 바꾼다.
                tempPath = $"{path}.{Guid.NewGuid():N}.tmp";
                using (var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write))
                {
                    var header = Encoding.ASCII.GetBytes(eTag + "\n");
                    stream.Write(header, 0, header.Length);
                    stream.Write(data, 0, data.Length);
                    stream.Flush(true);
                }

                File.Delete(path);
                File.Move(tempPath, path);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                TryDelete(tempPath);
            }
        }

        public void Delete(string url)
        {
            TryDelete(GetPath(url));
        }

        public void Prune()
        {
            try
            {
                if (!Directory.Exists(_directory))
                {
                    return;
                }

                foreach (var path in Directory.GetFiles(_directory))
                {
                    if (_utcNow() - File.GetLastWriteTimeUtc(path) > PruneAge)
                    {
                        TryDelete(path);
                    }
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // 다음에 켤 때 다시 시도한다.
            }
        }

        public static bool IsCacheable(string url)
        {
            return !string.IsNullOrEmpty(url) &&
                CacheablePaths.Any(path => url.IndexOf(path, StringComparison.Ordinal) >= 0);
        }

        // 계속 쓰는 파일을 Prune이 지우지 않게 한다. 실패해도 이미 읽은 이미지는 쓸 수 있다.
        private void MarkAsUsed(string path)
        {
            try
            {
                if (_utcNow() - File.GetLastWriteTimeUtc(path) > TimeSpan.FromDays(1))
                {
                    File.SetLastWriteTimeUtc(path, _utcNow());
                }
            }
            catch (Exception)
            {
                // 다음에 읽을 때 다시 시도한다.
            }
        }

        private static bool IsETag(string eTag)
        {
            return eTag != null && ETagFormat.IsMatch(eTag);
        }

        // 확장자가 .png여도 내용은 JPG일 수 있어 파일 앞부분으로 판단한다.
        private static bool IsImage(byte[] data)
        {
            return data != null && (StartsWith(data, PngSignature) || StartsWith(data, JpgSignature));
        }

        private static bool StartsWith(byte[] data, byte[] signature)
        {
            return data.Length > signature.Length && data.Take(signature.Length).SequenceEqual(signature);
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (path != null)
                {
                    File.Delete(path);
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // 지우지 못한 파일은 나중에 Prune이 지운다.
            }
        }

        private string GetPath(string url)
        {
            using var sha256 = SHA256.Create();
            var hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(url));
            return Path.Combine(_directory, BitConverter.ToString(hash).Replace("-", string.Empty));
        }
    }
}
