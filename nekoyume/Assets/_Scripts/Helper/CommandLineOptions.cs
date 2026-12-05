using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using CommandLine;
using Libplanet.Crypto;
using Nekoyume.Multiplanetary;
using UnityEngine;

namespace Nekoyume.Helper
{
    [Serializable]
    public class CommandLineOptions
    {
        public static readonly JsonSerializerOptions JsonOptions = new()
        {
            AllowTrailingCommas = true,
            Converters =
            {
                new StringEnumerableConverter(),
                new NullablePlanetIdJsonConverter()
            },
            DictionaryKeyPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            ReadCommentHandling = JsonCommentHandling.Skip
        };

        private string _planetRegistryUrl;

        private string _defaultPlanetId;

        private string _selectedPlanetId;

        private string privateKey;

        private bool privateKeyStdin;

        // stdin으로 받은 키는 문자열을 거치지 않고 PrivateKey로만 보관한다.
        private PrivateKey privateKeyValue;

        // null이면 Web3KeyStore.DefaultStore 따름
        private string keyStorePath;

        private string host;

        private int port;

        private bool noMiner;

        private string[] peers = new string[] { };

        private string[] iceServers = new string[] { };

        private string storagePath;

        private string storageType;

        private bool rpcClient;

        private string rpcServerHost;

        private string[] rpcServerHosts = { };

        private int rpcServerPort;

        private bool autoPlay;

        private bool consoleSink;

        private bool development;

        private bool maintenance;

        private bool testEnd;

        private string appProtocolVersion;

        private string[] trustedAppProtocolVersionSigners = new string[] { };

        private string language;

        private string awsSinkGuid;

        private string apiServerHost;

        private string onBoardingHost;

        private double sentrySampleRate = 0;

        private string marketServiceHost;

        private string meadPledgePortalUrl;

        private string iapServiceHost;

        private bool ingameDebugConsole;

        private string _arenaServiceHost;

        private string _seasonPassServiceHost;

        private string _googleMarketUrl;

        private string _appleMarketUrl;

        private string _oneStoreMarketUrl;

        private string mimirServiceHost;

        private bool _requiredUpdate;

        private string _guildServiceUrl;

        private string _guildIconBucket;

        private bool _enableGuestLogin;

        private bool _mixpanelDebugError;

        private bool _mixpanelDebugAssert;

        private bool _mixpanelDebugException;

        private bool _mixpanelDebugWarning;

        private string _sheetBucketUrl;

        private string _stateRestoreUrl;

        private string _webMarketUrl;

        public bool Empty { get; private set; } = true;

        public string genesisBlockPath;

        [Option("planet-registry-url", Required = false, HelpText = "planet registry url")]
        public string PlanetRegistryUrl
        {
            get => _planetRegistryUrl;
            set
            {
                _planetRegistryUrl = value;
                Empty = false;
            }
        }

        /// <summary>
        /// Use this if you want to set the default planet id which is used
        ///  earlier than the <see cref="PlanetSelector.DefaultPlanetId"/>.
        /// This is used if there is no selected planet id in the player prefs.
        /// PlayerPrefs key: <see cref="PlanetSelector.CachedPlanetIdStringKey"/>
        /// </summary>
        [Option("default-planet-id", Required = false, HelpText = "planet id")]
        public string DefaultPlanetId
        {
            get => _defaultPlanetId;
            set
            {
                _defaultPlanetId = value;
                Empty = false;
            }
        }

        /// <summary>
        /// Use this if you want to inject the selected planet id.
        /// It is usually used for standalone platforms with the launcher.
        /// </summary>
        [Option("selected-planet-id", Required = false, HelpText = "planet id")]
        public string SelectedPlanetId
        {
            get => _selectedPlanetId;
            set
            {
                _selectedPlanetId = value;
                Empty = false;
            }
        }

        [Option("private-key", Required = false, HelpText = "The private key to use.")]
        public string PrivateKey
        {
            get => privateKey;
            set
            {
                privateKey = value;
                Empty = false;
            }
        }

        /// <summary>
        /// Reads 32 raw private key bytes from stdin instead of taking the key
        /// through argv. The launcher writes exactly 32 bytes and closes the pipe.
        /// </summary>
        [Option("private-key-stdin", Required = false,
            HelpText = "Read 32 raw private key bytes from stdin.")]
        public bool PrivateKeyStdin
        {
            get => privateKeyStdin;
            set
            {
                privateKeyStdin = value;
                Empty = false;
            }
        }

        /// <summary>
        /// Key received through <see cref="PrivateKeyStdin"/>, or the legacy
        /// <see cref="PrivateKey"/> string parsed on demand. Prefer this over
        /// the string property: it never materializes a managed string for the
        /// stdin path.
        /// </summary>
        public PrivateKey GetPrivateKey()
        {
            if (privateKeyValue is not null)
            {
                return privateKeyValue;
            }

            return string.IsNullOrEmpty(privateKey) ? null : new PrivateKey(privateKey);
        }

        public bool HasPrivateKey =>
            privateKeyValue is not null || !string.IsNullOrEmpty(privateKey);

        /// <summary>
        /// Stores a key that came from a non-string source (stdin or the key
        /// store) and clears the deprecated string so it cannot be logged.
        /// </summary>
        public void SetPrivateKey(PrivateKey key)
        {
            privateKeyValue = key;
            privateKey = null;
        }

        [Option("keystore-path", Required = false, HelpText = "The keystore path.")]
        public string KeyStorePath
        {
            get => keyStorePath;
            set
            {
                keyStorePath = value;
                Empty = false;
            }
        }

        [Option("host", Required = false, HelpText = "The host name to use.")]
        public string Host
        {
            get => host;
            set
            {
                host = value;
                Empty = false;
            }
        }

        [Option("port", Required = false, HelpText = "The source port to use.")]
        public int? Port
        {
            get => port == 0 ? default(int?) : port;
            set
            {
                port = value ?? 0;
                Empty = false;
            }
        }

        [Option("no-miner", Required = false, HelpText = "Do not mine block.")]
        public bool NoMiner
        {
            get => noMiner;
            set
            {
                noMiner = value;
                Empty = false;
            }
        }

        [Option("ice-servers", Required = false, HelpText = "STUN/TURN servers to use. (Usage: --ice-servers serverA serverB ...)")]
        public IEnumerable<string> IceServers
        {
            get => iceServers;
            set
            {
                iceServers = value.ToArray();
                if (value.Any())
                {
                    Empty = false;
                }
            }
        }

        [Option("peer", Required = false, HelpText = "Peers to add. (Usage: --peer peerA peerB ...)")]
        public IEnumerable<string> Peers
        {
            get => peers;
            set
            {
                peers = value.ToArray();
                if (value.Any())
                {
                    Empty = false;
                }
            }
        }

        [Option("storage-path", Required = false, HelpText = "The path to store game data.")]
        public string StoragePath
        {
            get => storagePath;
            set
            {
                storagePath = value;
                Empty = false;
            }
        }

        [Option("storage-type", Required = false, HelpText = "The storage type to use.")]
        public string StorageType
        {
            get => storageType;
            set
            {
                storageType = value;
                Empty = false;
            }
        }

        [Option("rpc-client", Required = false, HelpText = "Play in client mode.")]
        public bool RpcClient
        {
            get => rpcClient;
            set
            {
                rpcClient = value;
                Empty = false;
            }
        }

        [Option("rpc-server-host", Required = false, HelpText = "The host name for client mode.")]
        public string RpcServerHost
        {
            get => rpcServerHost;
            set
            {
                rpcServerHost = value;
                Empty = false;
            }
        }

        [Option("rpc-server-hosts", Required = false, HelpText = "The host names for client mode.")]
        public IEnumerable<string> RpcServerHosts
        {
            get => rpcServerHosts;
            set
            {
                rpcServerHosts = value.ToArray();
                if (value.Any())
                {
                    Empty = false;
                }
            }
        }

        [Option("mimir-service-hosts", Required = false, HelpText = "The host names for client mode.")]
        public string MimirServiceHost
        {
            get => mimirServiceHost;
            set
            {
                mimirServiceHost = value;
                Empty = false;
            }
        }

        [Option("rpc-server-port", Required = false, HelpText = "The port number for client mode.")]
        public int RpcServerPort
        {
            get => rpcServerPort;
            set
            {
                rpcServerPort = value;
                Empty = false;
            }
        }

        private bool rpcKeepaliveDisabled;

        private int rpcKeepaliveTimeMs;

        private int rpcKeepaliveTimeoutMs;

        [Option("rpc-keepalive-disabled", Required = false,
            HelpText = "Disable gRPC HTTP/2 keepalive PINGs on the RPC channel.")]
        public bool RpcKeepaliveDisabled
        {
            get => rpcKeepaliveDisabled;
            set
            {
                rpcKeepaliveDisabled = value;
                Empty = false;
            }
        }

        [Option("rpc-keepalive-time-ms", Required = false,
            HelpText = "gRPC keepalive PING interval in ms. 0 = use built-in default. " +
                "Values below ~10000 risk server-side ENHANCE_YOUR_CALM rejection.")]
        public int RpcKeepaliveTimeMs
        {
            get => rpcKeepaliveTimeMs;
            set
            {
                rpcKeepaliveTimeMs = value;
                Empty = false;
            }
        }

        [Option("rpc-keepalive-timeout-ms", Required = false,
            HelpText = "gRPC keepalive PING ACK timeout in ms. 0 = use built-in default.")]
        public int RpcKeepaliveTimeoutMs
        {
            get => rpcKeepaliveTimeoutMs;
            set
            {
                rpcKeepaliveTimeoutMs = value;
                Empty = false;
            }
        }

        [Option("auto-play", Required = false, HelpText = "Play automatically in background.")]
        public bool AutoPlay
        {
            get => autoPlay;
            set
            {
                autoPlay = value;
                Empty = false;
            }
        }

        [Option("console-sink", Required = false, HelpText = "Write logs on console.")]
        public bool ConsoleSink
        {
            get => consoleSink;
            set
            {
                consoleSink = value;
                Empty = false;
            }
        }

        [Option("development", Required = false, HelpText = "Turn on development mode.")]
        public bool Development
        {
            get => development;
            set
            {
                development = value;
                Empty = false;
            }
        }

        [Option("maintenance", Required = false, HelpText = "Turn on maintenance mode.")]
        public bool Maintenance
        {
            get => maintenance;
            set
            {
                maintenance = value;
                Empty = false;
            }
        }

        [Option("maintenance-max-version", Required = false,
            HelpText = "Apply maintenance only to versions <= this value (e.g. '420.0.1'). No limit if empty.")]
        public string MaintenanceMaxVersion
        {
            get => _maintenanceMaxVersion;
            set
            {
                _maintenanceMaxVersion = value;
                Empty = false;
            }
        }

        private string _maintenanceMaxVersion;

        [Option("min-required-version", Required = false,
            HelpText = "Minimum required version. Clients below this version are forced to update (e.g. '420.0.2').")]
        public string MinRequiredVersion
        {
            get => _minRequiredVersion;
            set
            {
                _minRequiredVersion = value;
                Empty = false;
            }
        }

        private string _minRequiredVersion;

        [Option("testEnd", Required = false, HelpText = "Test has ended.")]
        public bool TestEnd
        {
            get => testEnd;
            set
            {
                testEnd = value;
                Empty = false;
            }
        }

        [Option('V', "app-protocol-version",
            Required = false,
            HelpText = "App protocol version token.")]
        public string AppProtocolVersion
        {
            get => appProtocolVersion;
            set
            {
                appProtocolVersion = value;
                Empty = false;
            }
        }

        [Option('T', "trusted-app-protocol-version-signer",
            Required = false,
            HelpText = "Trustworthy signers who claim new app protocol versions")]
        public IEnumerable<string> TrustedAppProtocolVersionSigners
        {
            get => trustedAppProtocolVersionSigners;
            set
            {
                trustedAppProtocolVersionSigners = value.ToArray();
                if (trustedAppProtocolVersionSigners.Any())
                {
                    Empty = false;
                }
            }
        }

        [Option("genesis-block-path", Required = false)]
        public string GenesisBlockPath
        {
            get => genesisBlockPath;
            set
            {
                genesisBlockPath = value;
                Empty = false;
            }
        }

        [Option("language", Required = false, HelpText = "Choose language.")]
        public string Language
        {
            get => language;
            set
            {
                language = value;
                Empty = false;
            }
        }

        /// <summary>
        /// DataProvider Host.
        /// </summary>
        [Option("api-server-host", Required = false, HelpText = "Host for the internal api client.")]
        public string ApiServerHost
        {
            get => apiServerHost;
            set
            {
                apiServerHost = value;
                Empty = false;
            }
        }

        /// <summary>
        /// WorldBoss Host.
        /// </summary>
        [Obsolete]
        [Option("on-boarding-host", Required = false, HelpText = "on boarding host")]
        public string OnBoardingHost
        {
            get => onBoardingHost;
            set
            {
                onBoardingHost = value;
                Empty = false;
            }
        }

        [Option("sentry-sample-rate", Required = false, HelpText = "sample rate for sentry trace")]
        public double SentrySampleRate
        {
            get => sentrySampleRate;
            set
            {
                sentrySampleRate = value;
                Empty = false;
            }
        }

        [Option("market-service-host", Required = false, HelpText = "shop service host")]
        public string MarketServiceHost
        {
            get => marketServiceHost;
            set
            {
                marketServiceHost = value;
                Empty = false;
            }
        }

        [Option("mead-pledge-portal-url", Required = false, HelpText = "mead pledge portal url")]
        public string MeadPledgePortalUrl
        {
            get => meadPledgePortalUrl;
            set
            {
                meadPledgePortalUrl = value;
                Empty = false;
            }
        }

        [Option("iap-service-host", Required = false, HelpText = "iap server host")]
        public string IAPServiceHost
        {
            get => iapServiceHost;
            set
            {
                iapServiceHost = value;
                Empty = false;
            }
        }

        [Option("ingame-debug-console", Required = false, HelpText = "Turn on ingame debug console")]
        public bool IngameDebugConsole
        {
            get => ingameDebugConsole;
            set
            {
                ingameDebugConsole = value;
                Empty = false;
            }
        }

        [Option("arena-service-host", Required = false, HelpText = "arena service host")]
        public string ArenaServiceHost
        {
            get => _arenaServiceHost;
            set
            {
                _arenaServiceHost = value;
                Empty = false;
            }
        }

        [Option("season-pass-service-host", Required = false, HelpText = "season pass service host")]
        public string SeasonPassServiceHost
        {
            get => _seasonPassServiceHost;
            set
            {
                _seasonPassServiceHost = value;
                Empty = false;
            }
        }

        [Option("portal-host", Required = false, HelpText = "portal service host (NCU link-status)")]
        public string PortalHost
        {
            get => _portalHost;
            set
            {
                _portalHost = value;
                Empty = false;
            }
        }
        private string _portalHost;

        [Option("google-market-url", Required = false, HelpText = "google market url")]
        public string GoogleMarketUrl
        {
            get => _googleMarketUrl;
            set
            {
                _googleMarketUrl = value;
                Empty = false;
            }
        }

        [Option("apple-market-url", Required = false, HelpText = "apple market url")]
        public string AppleMarketUrl
        {
            get => _appleMarketUrl;
            set
            {
                _appleMarketUrl = value;
                Empty = false;
            }
        }

        /// <summary>
        /// 원스토어 상품 상세 페이지 주소. 원스토어 빌드(ONESTORE)의 업데이트 안내가 여기로 보낸다.
        /// </summary>
        /// <remarks>
        /// 원스토어 연동 규격의 단축 URL <c>https://onesto.re/{PID}</c> 형태만 쓴다 — 원스토어 앱이
        /// 없으면 웹 상세 페이지로 자동 폴백한다. <c>onestore://common/product/{PID}</c> 스킴은
        /// 원스토어 앱이 없는 기기에서 조용히 아무 일도 하지 않으므로(<c>Util.OpenURL</c> 에 스킴
        /// 가드가 없다) 쓰지 말 것. PID 는 원스토어에 상품을 등록해야 발급된다.
        /// </remarks>
        [Option("one-store-market-url", Required = false, HelpText = "one store market url")]
        public string OneStoreMarketUrl
        {
            get => _oneStoreMarketUrl;
            set
            {
                _oneStoreMarketUrl = value;
                Empty = false;
            }
        }

        [Option("required-update", Required = false, HelpText = "required update")]
        public bool RequiredUpdate
        {
            get => _requiredUpdate;
            set
            {
                _requiredUpdate = value;
                Empty = false;
            }
        }

        [Obsolete("Removed from event guild logic on client")]
        [Option("guild-service-url", Required = false, HelpText = "guild service url")]
        public string GuildServiceUrl
        {
            get => _guildServiceUrl;
            set
            {
                _guildServiceUrl = value;
                Empty = false;
            }
        }

        [Option("guild-icon-bucket", Required = false, HelpText = "guild icon s3 bucket url")]
        public string GuildIconBucket
        {
            get => _guildIconBucket;
            set
            {
                _guildIconBucket = value;
                Empty = false;
            }
        }

        [Option("enable-guest-login", Required = false, HelpText = "enable guest login")]
        public bool EnableGuestLogin
        {
            get => _enableGuestLogin;
            set
            {
                _enableGuestLogin = value;
                Empty = false;
            }
        }

        [Option("mixpanel-debug-error", Required = false, HelpText = "mixpanel debug error")]
        public bool MixpanelDebugError
        {
            get => _mixpanelDebugError;
            set
            {
                _mixpanelDebugError = value;
                Empty = false;
            }
        }

        [Option("mixpanel-debug-assert", Required = false, HelpText = "mixpanel debug assert")]
        public bool MixpanelDebugAssert
        {
            get => _mixpanelDebugAssert;
            set
            {
                _mixpanelDebugAssert = value;
                Empty = false;
            }
        }

        [Option("mixpanel-debug-exception", Required = false, HelpText = "mixpanel debug exception")]
        public bool MixpanelDebugException
        {
            get => _mixpanelDebugException;
            set
            {
                _mixpanelDebugException = value;
                Empty = false;
            }
        }

        [Option("mixpanel-debug-warning", Required = false, HelpText = "mixpanel debug warning")]
        public bool MixpanelDebugWarning
        {
            get => _mixpanelDebugWarning;
            set
            {
                _mixpanelDebugWarning = value;
                Empty = false;
            }
        }

        [Option("sheet-bucket-url", Required = false, HelpText = "table sheets bucket url")]
        public string SheetBucketUrl
        {
            get => _sheetBucketUrl;
            set
            {
                _sheetBucketUrl = value;
                Empty = false;
            }
        }

        [Option("state-restore-url", Required = false, HelpText = "state restore url")]
        public string StateRestoreUrl
        {
            get => _stateRestoreUrl;
            set
            {
                _stateRestoreUrl = value;
                Empty = false;
            }
        }

        [Option("web-market-url", Required = false, HelpText = "web market url")]
        public string WebMarketUrl
        {
            get => _webMarketUrl;
            set
            {
                _webMarketUrl = value;
                Empty = false;
            }
        }

        public override string ToString()
        {
            var result = "";
            IEnumerable<PropertyInfo> properties = GetType().GetProperties(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

            foreach (var property in properties)
            {
                var optAttr = Attribute.GetCustomAttribute(property, typeof(OptionAttribute)) as OptionAttribute;
                if (optAttr != null && property.GetValue(this) != null)
                {
                    // Never let the raw key reach Player.log / log sinks.
                    if (optAttr.LongName == "private-key")
                    {
                        result += $"[{optAttr.LongName}]    <redacted>\n";
                        continue;
                    }

                    if (property.PropertyType.ToString() == "System.Collections.Generic.IEnumerable`1[System.String]")
                    {
                        var value = property.GetValue(this) as string[];

                        if (value.Length == 0)
                        {
                            continue;
                        }

                        result += $"[{optAttr.LongName}]\n";
                        foreach (var item in value)
                        {
                            result += $"            {item}\n";
                        }
                    }
                    else
                    {
                        result += $"[{optAttr.LongName}]    {property.GetValue(this)}\n";
                    }
                }
            }

            return result;
        }

        public static CommandLineOptions Load(string localPath)
        {
            var options = CommandLineParser.GetCommandLineOptions<CommandLineOptions>();
            if (options != null && !options.Empty)
            {
                if (options.PrivateKeyStdin)
                {
                    options.privateKeyValue = StdinPrivateKey.Load();
                }
                else if (!string.IsNullOrEmpty(options.PrivateKey))
                {
                    NcDebug.LogWarning(
                        "[CommandLineOptions] --private-key is deprecated: the key is " +
                        "visible in the process argv. Use --private-key-stdin.");
                }

                NcDebug.Log($"Get options from commandline.");
                return options;
            }

#if !UNITY_EDITOR && UNITY_ANDROID
            // error: current no clo.json
            UnityEngine.WWW www = new UnityEngine.WWW(Platform.GetStreamingAssetsPath("clo.json"));
            while (!www.isDone)
            {
                // wait for data load
            }
            return JsonSerializer.Deserialize<CommandLineOptions>(www.text, JsonOptions);
#else
            if (File.Exists(localPath))
            {
                NcDebug.Log($"Get options from local: {localPath}");
                var localOptions = JsonSerializer.Deserialize<CommandLineOptions>(
                    File.ReadAllText(localPath), JsonOptions);
                if (!string.IsNullOrEmpty(localOptions?.PrivateKey))
                {
                    NcDebug.LogWarning(
                        $"[CommandLineOptions] privateKey in {localPath} is deprecated: " +
                        "the key is stored in plaintext on disk. Use --private-key-stdin.");
                }

                return localOptions;
            }
#endif

            NcDebug.LogErrorFormat("Failed to find {0}. Using default options.", localPath);
            return new CommandLineOptions();
        }

        public class StringEnumerableConverter : JsonConverter<IEnumerable<string>>
        {
            public override IEnumerable<string> Read(
                ref Utf8JsonReader reader,
                Type typeToConvert,
                JsonSerializerOptions options)
            {
                if (reader.TokenType != JsonTokenType.StartArray)
                {
                    throw new JsonException("Expected a start of an array");
                }

                if (!reader.Read())
                {
                    throw new JsonException("Expected an end of an array or a string");
                }

                var result = new List<string>();
                while (reader.TokenType != JsonTokenType.EndArray)
                {
                    result.Add(reader.GetString());
                    if (!reader.Read())
                    {
                        throw new JsonException("Expected an end of an array or a string");
                    }
                }

                if (reader.TokenType != JsonTokenType.EndArray)
                {
                    throw new JsonException("Expected an end of an array");
                }

                return result;
            }

            public override void Write(
                Utf8JsonWriter writer,
                IEnumerable<string> value,
                JsonSerializerOptions options)
            {
                writer.WriteStartArray();
                foreach (var el in value)
                {
                    writer.WriteStringValue(el);
                }

                writer.WriteEndArray();
            }
        }
    }
}
