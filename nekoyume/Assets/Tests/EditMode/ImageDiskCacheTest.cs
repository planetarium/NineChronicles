using System;
using System.IO;
using Nekoyume.Helper;
using NUnit.Framework;

namespace Tests.EditMode
{
    public class ImageDiskCacheTest
    {
        private const string Url = "https://assets.example.com/shop/images/product/detail/a.png";
        private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 1, 2, 3 };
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
        public void Load_ReturnsSavedImage_AfterRestart()
        {
            _cache.Save(Url, Png);
            CollectionAssert.AreEqual(Png, new ImageDiskCache(_directory, () => _now).Load(Url));
        }

        [Test]
        public void Save_AcceptsJpgContent_WithPngName()
        {
            _cache.Save(Url, Jpg);
            CollectionAssert.AreEqual(Jpg, _cache.Load(Url));
        }

        [Test]
        public void Save_ReplacesOldImage_AndLeavesNoTempFile()
        {
            _cache.Save(Url, Png);
            _cache.Save(Url, Jpg);
            CollectionAssert.AreEqual(Jpg, _cache.Load(Url));
            Assert.AreEqual(1, Directory.GetFiles(_directory).Length);
        }

        [Test]
        public void Load_ReturnsNull_AfterLifetime()
        {
            _cache.Save(Url, Png);
            SetAge(ImageDiskCache.Lifetime - TimeSpan.FromMinutes(1));
            Assert.IsNotNull(_cache.Load(Url));
            SetAge(ImageDiskCache.Lifetime + TimeSpan.FromMinutes(1));
            Assert.IsNull(_cache.Load(Url));
        }

        [Test]
        public void Load_ReturnsNull_WhenClockMovedBack()
        {
            _cache.Save(Url, Png);
            _now -= TimeSpan.FromDays(1);
            Assert.IsNull(_cache.Load(Url));
        }

        [Test]
        public void Load_ReturnsNull_WhenFileIsBroken()
        {
            _cache.Save(Url, Png);
            File.WriteAllText(Directory.GetFiles(_directory)[0], "<html>");
            Assert.IsNull(_cache.Load(Url));
        }

        [TestCase("https://example.com/clan/1.png")]
        [TestCase("")]
        [TestCase(null)]
        public void Save_IgnoresOtherUrls(string url)
        {
            _cache.Save(url, Png);
            Assert.IsNull(_cache.Load(url));
            Assert.IsFalse(Directory.Exists(_directory));
        }

        [Test]
        public void Save_IgnoresNonImage()
        {
            _cache.Save(Url, new byte[] { 1, 2, 3, 4, 5 });
            _cache.Save(Url, null);
            Assert.IsNull(_cache.Load(Url));
        }

        [Test]
        public void Save_DoesNotThrow_WhenDirectoryIsUnavailable()
        {
            File.WriteAllText(_directory, "not a directory");
            try
            {
                Assert.DoesNotThrow(() => _cache.Save(Url, Png));
                Assert.IsNull(_cache.Load(Url));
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
            _cache.Save(Url, Png);
            SetAge(ImageDiskCache.PruneAge + TimeSpan.FromDays(1));
            _cache.Save(Url + "?new", Jpg);
            _cache.Prune();
            Assert.AreEqual(1, Directory.GetFiles(_directory).Length);
            CollectionAssert.AreEqual(Jpg, _cache.Load(Url + "?new"));
        }

        private void SetAge(TimeSpan age)
        {
            File.SetLastWriteTimeUtc(Directory.GetFiles(_directory)[0], _now - age);
        }
    }
}
