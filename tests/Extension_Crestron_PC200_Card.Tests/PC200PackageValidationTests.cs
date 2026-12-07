using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using Extension_Crestron_PC200_Card.Controller;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Extension_Crestron_PC200_Card.Tests
{
    public class PC200PackageValidationTests
    {
        private static string RepoRoot
        {
            get
            {
                var dir = new DirectoryInfo(AppContext.BaseDirectory);
                while (dir != null && !File.Exists(Path.Combine(dir.FullName, "src", "Extension_Crestron_PC200_Card", "Extension_Crestron_PC200_Card.csproj")))
                {
                    dir = dir.Parent;
                }
                Assert.NotNull(dir);
                return dir.FullName;
            }
        }

        private static string DriverDir => Path.Combine(RepoRoot, "src", "Extension_Crestron_PC200_Card");

        [Fact]
        public void UiDefinitionAndTranslations_MustBeUtf8WithoutBom()
        {
            var files = new[]
            {
                Path.Combine(DriverDir, "IncludeInPkg", "UiDefinitions", "PC200CardUi.xml"),
                Path.Combine(DriverDir, "IncludeInPkg", "Translations", "en-US.json"),
                Path.Combine(DriverDir, "IncludeInPkg", "Translations", "es-ES.json")
            };

            foreach (var file in files)
            {
                Assert.True(File.Exists(file), $"Missing required file: {file}");
                var bytes = File.ReadAllBytes(file);
                var hasBom = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF;
                Assert.False(hasBom, $"Crestron Home requires UTF-8 WITHOUT BOM for: {Path.GetFileName(file)}");
            }
        }

        [Fact]
        public void AllTranslationKeysInUiAndEvents_ExistInAllTranslationFiles()
        {
            var uiXml = File.ReadAllText(Path.Combine(DriverDir, "IncludeInPkg", "UiDefinitions", "PC200CardUi.xml"));
            var keys = Regex.Matches(uiXml, @"""\^([A-Za-z0-9_]+)""")
                .Cast<Match>()
                .Select(m => m.Groups[1].Value)
                .ToHashSet(StringComparer.Ordinal);

            var driverSource = File.ReadAllText(Path.Combine(DriverDir, "PC200CardDriver.cs"));
            foreach (Match match in Regex.Matches(driverSource, @"\[ProgrammableEvent\(""\^([A-Za-z0-9_]+)""\)\]"))
            {
                keys.Add(match.Groups[1].Value);
            }

            Assert.NotEmpty(keys);

            var translationFiles = Directory.GetFiles(Path.Combine(DriverDir, "IncludeInPkg", "Translations"), "*.json");
            Assert.True(translationFiles.Length >= 2);

            foreach (var file in translationFiles)
            {
                var dict = JObject.Parse(File.ReadAllText(file));
                foreach (var key in keys)
                {
                    Assert.True(dict.ContainsKey(key), $"Missing translation key '{key}' in {Path.GetFileName(file)}");
                }
            }
        }

        [Fact]
        public void AllPropertyBindingsInUiDefinition_ExistOnController()
        {
            var uiXml = File.ReadAllText(Path.Combine(DriverDir, "IncludeInPkg", "UiDefinitions", "PC200CardUi.xml"));
            var boundProps = Regex.Matches(uiXml, @"""\{([A-Za-z0-9_]+)\}""")
                .Cast<Match>()
                .Select(m => m.Groups[1].Value)
                .ToHashSet(StringComparer.Ordinal);

            Assert.NotEmpty(boundProps);

            foreach (var propKey in boundProps)
            {
                Assert.Contains(propKey, PC200CardController.DefinedPropertyKeys);
            }
        }

        [Fact]
        public void DriverDataJson_HasRequiredCrestronExtensionFields()
        {
            var jsonPath = Path.Combine(DriverDir, "Extension_Crestron_PC200_Card.json");
            var root = JObject.Parse(File.ReadAllText(jsonPath));
            var general = root["CrestronSerialDeviceApi"]?["GeneralInformation"] as JObject;
            var ext = general?["ExtensionDeviceData"] as JObject;
            var comm = root["CrestronSerialDeviceApi"]?["Api"]?["Communication"] as JObject;

            Assert.NotNull(general);
            Assert.NotNull(ext);
            Assert.NotNull(comm);
            Assert.True(ext.Value<bool>("IsExtensionDevice"));
            Assert.Equal("Outlet", general.Value<string>("DeviceType"));
            Assert.Equal("16.00.000", general.Value<string>("SdkVersion"));
            Assert.Equal("Crestron", general.Value<string>("Manufacturer"));
            Assert.True(Guid.TryParse(general.Value<string>("Guid"), out _));
            Assert.Equal(5, comm.Value<int>("CommunicationType"));
        }

        [Fact]
        public void UiDefinitionXml_IsWellFormedXml()
        {
            var uiPath = Path.Combine(DriverDir, "IncludeInPkg", "UiDefinitions", "PC200CardUi.xml");
            var doc = new XmlDocument();
            doc.Load(uiPath);
            Assert.Equal("uidefinition", doc.DocumentElement?.Name);
        }
    }
}
