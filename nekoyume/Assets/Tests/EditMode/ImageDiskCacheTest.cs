using System;
using System.IO;
using System.Linq;
using System.Text;
using Nekoyume.Helper;
using NUnit.Framework;

namespace Tests.EditMode
{
    public class ImageDiskCacheTest
    {
        private const string Url = "https://assets.example.com/shop/images/product/detail/a.png";
        private const string ETag = "\"0f1abe5198732244479963a0c56e23b6\"";
        private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 1, 2 };
        private static readonly byte[] Jpg = { 0xFF, 0xD8, 0xFF, 4, 5, 6 };

        private string _directory;
        private DateTime _now;
        private ImageDiskCache _cache;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            _now = DateTime.UtcNow.AddMinutes(1);
            _cache = new ImageDiskCache(_directory, () => _now);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, true);
            }
        }

        [Test]
        public void Load_ReturnsNull_WhenNothingSaved()
        {
            Assert.IsNull(_cache.Load(Url));
        }

        [Test]
        public void Load_ReturnsSavedImageAndETag_AfterRestart()
        {
            _cache.Save(Url, Png, ETag);
            var saved = new ImageDiskCache(_directory, () => _now).Load(Url);
            CollectionAssert.AreEqual(Png, saved.Data);
            Assert.AreEqual(ETag, saved.ETag);
        }

        [Test]
        public void Save_AcceptsJpgContent_WithPngName()
        {
            _cache.Save(Url, Jpg, "W/" + ETag);
            CollectionAssert.AreEqual(Jpg, _cache.Load(Url).Data);
            Assert.AreEqual("W/" + ETag, _cache.Load(Url).ETag);
        }

        [Test]
        public void Save_ReplacesOldImage_AndLeavesNoTempFile()
        {
            _cache.Save(Url, Png, ETag);
            _cache.Save(Url, Jpg, "\"new\"");
            CollectionAssert.AreEqual(Jpg, _cache.Load(Url).Data);
            Assert.AreEqual("\"new\"", _cache.Load(Url).ETag);
            Assert.AreEqual(1, Directory.GetFiles(_directory).Length);
        }

        [TestCase("<html>")]
        [TestCase("\"a\"")]
        [TestCase("\"a\"\n<html>")]
        [TestCase("")]
        public void Load_ReturnsNull_WhenFileIsBroken(string content)
        {
            _cache.Save(Url, Png, ETag);
            File.WriteAllText(Directory.GetFiles(_directory)[0], content);
            Assert.IsNull(_cache.Load(Url));
        }

        [Test]
        public void Load_ReturnsNull_WhenETagIsBroken()
        {
            _cache.Save(Url, Png, ETag);
            var path = Directory.GetFiles(_directory)[0];
            File.WriteAllBytes(path, Encoding.ASCII.GetBytes("\"a\"\r\n").Concat(Png).ToArray());
            Assert.IsNull(_cache.Load(Url));
            File.WriteAllBytes(path, Encoding.ASCII.GetBytes("\"a\"\n").Concat(Png).ToArray());
            Assert.IsNotNull(_cache.Load(Url));
        }

        [TestCase("https://example.com/clan/1.png")]
        [TestCase("")]
        [TestCase(null)]
        public void Save_IgnoresOtherUrls(string url)
        {
            _cache.Save(url, Png, ETag);
            Assert.IsNull(_cache.Load(url));
            Assert.IsFalse(Directory.Exists(_directory));
        }

        // ETag가 없으면 나중에 바뀌었는지 물을 수 없으므로 저장하지 않는다.
        [TestCase(null)]
        [TestCase("")]
        [TestCase("no-quotes")]
        [TestCase("\"line\nbreak\"")]
        [TestCase("\"a\"\n")]
        public void Save_IgnoresInvalidETag(string eTag)
        {
            _cache.Save(Url, Png, eTag);
            Assert.IsFalse(Directory.Exists(_directory));
        }

        [Test]
        public void Save_IgnoresNonImage()
        {
            _cache.Save(Url, new byte[] { 1, 2, 3, 4, 5 }, ETag);
            _cache.Save(Url, null, ETag);
            Assert.IsFalse(Directory.Exists(_directory));
        }

        [Test]
        public void Delete_RemovesOnlyThatImage()
        {
            _cache.Save(Url, Png, ETag);
            _cache.Save(Url + "?other", Jpg, ETag);
            _cache.Delete(Url);
            Assert.IsNull(_cache.Load(Url));
            Assert.IsNotNull(_cache.Load(Url + "?other"));
            Assert.DoesNotThrow(() => _cache.Delete(Url));
        }

        [Test]
        public void Save_DoesNotThrow_WhenDirectoryIsUnavailable()
        {
            File.WriteAllText(_directory, "not a directory");
            try
            {
                Assert.DoesNotThrow(() => _cache.Save(Url, Png, ETag));
                Assert.IsNull(_cache.Load(Url));
                Assert.DoesNotThrow(() => _cache.Delete(Url));
                Assert.DoesNotThrow(() => _cache.Prune());
            }
            finally
            {
                File.Delete(_directory);
            }
        }

        [Test]
        public void Prune_DeletesOnlyOldFiles()
        {
            _cache.Save(Url, Png, ETag);
            SetAge(ImageDiskCache.PruneAge + TimeSpan.FromDays(1));
            _cache.Save(Url + "?new", Jpg, ETag);
            _cache.Prune();
            Assert.AreEqual(1, Directory.GetFiles(_directory).Length);
            CollectionAssert.AreEqual(Jpg, _cache.Load(Url + "?new").Data);
        }

        [Test]
        public void Prune_KeepsOldFile_WhenRecentlyLoaded()
        {
            _cache.Save(Url, Png, ETag);
            SetAge(ImageDiskCache.PruneAge + TimeSpan.FromDays(1));
            Assert.IsNotNull(_cache.Load(Url));
            _cache.Prune();
            Assert.IsNotNull(_cache.Load(Url));
        }

        private void SetAge(TimeSpan age)
        {
            File.SetLastWriteTimeUtc(Directory.GetFiles(_directory)[0], _now - age);
        }
    }
}
