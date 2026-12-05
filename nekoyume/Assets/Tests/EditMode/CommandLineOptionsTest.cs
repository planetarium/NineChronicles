using System;
using System.IO;
using System.Linq;
using System.Threading;
using Libplanet.Crypto;
using Nekoyume.Helper;
using Nekoyume.L10n;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tests.EditMode
{
    public class CommandLineOptionsTest
    {
        private static string jsonFixturePath = $"{Application.dataPath}/Tests/EditMode/Fixtures";
        [Test]
        public void EmptyJson()
        {
            var opt = CommandLineOptions.Load(Path.Combine(jsonFixturePath, "clo_empty.json"));
            Assert.Null(opt.Port);
            Assert.Null(opt.Host);
            Assert.IsFalse(opt.NoMiner);
            Assert.IsEmpty(opt.Peers);
            Assert.Null(opt.PrivateKey);
            Assert.Null(opt.StoragePath);
        }

        [Test]
        public void P2PSeed()
        {
            var opt = CommandLineOptions.Load(Path.Combine(jsonFixturePath, "clo_seed.json"));
            Assert.AreEqual(5555, opt.Port);
            Assert.AreEqual("test.planetariumhq.com", opt.Host);
            Assert.IsFalse(opt.NoMiner);
            Assert.IsEmpty(opt.Peers);
            Assert.AreEqual("abcdefg", opt.PrivateKey);
            Assert.AreEqual(@"C:\Data", opt.StoragePath);
        }

        [Test]
        public void P2PNoMiner()
        {
            var opt = CommandLineOptions.Load(Path.Combine(jsonFixturePath, "clo_nominer.json"));
            Assert.Null(opt.Port);
            Assert.Null(opt.Host);
            Assert.IsTrue(opt.NoMiner);
            Assert.AreEqual(opt.Peers, new[] { "02ed49dbe0f2c34d9dff8335d6dd9097f7a3ef17dfb5f048382eebc7f451a50aa1,nekoalpha-tester0.koreacentral.cloudapp.azure.com,58598" });
            Assert.AreEqual("abcdefg", opt.PrivateKey);
            Assert.Null(opt.StoragePath);
        }

        [Test]
        public void ToStringRedactsPrivateKey()
        {
            var opt = new CommandLineOptions
            {
                PrivateKey = "abcdefg",
            };

            var text = opt.ToString();
            StringAssert.Contains("<redacted>", text);
            StringAssert.DoesNotContain("abcdefg", text);
        }

        [Test]
        public void StdinPrivateKeyLoads32BytesAndClearsBuffer()
        {
            var keyBytes = Enumerable.Range(1, 32).Select(i => (byte)i).ToArray();
            var expected = new PrivateKey(keyBytes).Address;
            var stream = new CapturingStream(keyBytes);

            var privateKey = StdinPrivateKey.LoadFromStream(stream, 1000);

            Assert.AreEqual(expected, privateKey.Address);
            Assert.IsNotNull(stream.LastBuffer);
            Assert.IsTrue(stream.LastBuffer.All(b => b == 0));
        }

        [Test]
        public void StdinPrivateKeyShortInputThrows()
        {
            using var stream = new MemoryStream(new byte[5]);
            Assert.Throws<EndOfStreamException>(
                () => StdinPrivateKey.LoadFromStream(stream, 1000));
        }

        [Test]
        public void StdinPrivateKeyTimeoutThrows()
        {
            var stream = new BlockingStream();
            try
            {
                Assert.Throws<TimeoutException>(
                    () => StdinPrivateKey.LoadFromStream(stream, 100));
            }
            finally
            {
                stream.Release();
            }
        }

        [Test]
        public void Language()
        {
            Console.WriteLine(LanguageType.Korean);
            var opt = CommandLineOptions.Load(Path.Combine(jsonFixturePath, "clo_language.json"));
            Assert.AreEqual(LanguageType.Korean, LanguageTypeMapper.ISO639(opt.Language));
        }

        private sealed class CapturingStream : MemoryStream
        {
            public byte[] LastBuffer { get; private set; }

            public CapturingStream(byte[] buffer)
                : base(buffer)
            {
            }

            public override int Read(byte[] buffer, int offset, int count)
            {
                LastBuffer = buffer;
                return base.Read(buffer, offset, count);
            }
        }

        private sealed class BlockingStream : Stream
        {
            private readonly ManualResetEventSlim _release = new(false);

            public void Release() => _release.Set();

            public override int Read(byte[] buffer, int offset, int count)
            {
                _release.Wait();
                return 0;
            }

            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();

            public override long Position
            {
                get => throw new NotSupportedException();
                set => throw new NotSupportedException();
            }

            public override void Flush()
            {
            }

            public override long Seek(long offset, SeekOrigin origin) =>
                throw new NotSupportedException();

            public override void SetLength(long value) =>
                throw new NotSupportedException();

            public override void Write(byte[] buffer, int offset, int count) =>
                throw new NotSupportedException();
        }
    }
}
