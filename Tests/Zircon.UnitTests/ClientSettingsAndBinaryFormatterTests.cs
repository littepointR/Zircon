using Library;
using Library.MirDB;
using Library.SystemModels;
using MirDB;
using Server.DBModels;
using Server.Envir;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using Xunit;

namespace Zircon.UnitTests
{
    [Collection("PostgresTestDb")]
    public sealed class ClientSettingsAndBinaryFormatterTests
    {
        private static string FindRepoRoot()
        {
            string dir = AppContext.BaseDirectory;
            while (!string.IsNullOrEmpty(dir))
            {
                if (File.Exists(Path.Combine(dir, "Zircon Server.sln")))
                    return dir;
                dir = Path.GetDirectoryName(dir);
            }

            throw new DirectoryNotFoundException("Could not locate Zircon Server.sln above BaseDirectory.");
        }

        [Fact]
        public void ClientAndSolution_HaveZeroBinaryFormatterReferences()
        {
            string root = FindRepoRoot();
            string clientCsproj = File.ReadAllText(Path.Combine(root, "Client", "Client.csproj"));
            Assert.DoesNotContain("EnableUnsafe" + "BinaryFormatter" + "Serialization", clientCsproj, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("System.Runtime.Serialization." + "Formatters", clientCsproj, StringComparison.OrdinalIgnoreCase);

            XDocument resourcesDoc = XDocument.Load(Path.Combine(root, "Client", "Properties", "Resources.resx"));
            foreach (XElement dataElem in resourcesDoc.Root.Elements("data"))
            {
                string name = (string)dataElem.Attribute("name") ?? string.Empty;
                string mimetype = (string)dataElem.Attribute("mimetype") ?? string.Empty;
                Assert.NotEqual("Zircon", name);
                Assert.DoesNotContain("binary.base64", mimetype, StringComparison.OrdinalIgnoreCase);
            }

            string forbiddenClass = "Binary" + "Formatter";
            string forbiddenNamespace = "System.Runtime.Serialization." + "Formatters";

            foreach (string file in Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories))
            {
                if (file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase) ||
                    file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (file.EndsWith("ClientSettingsAndBinaryFormatterTests.cs", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (!file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) &&
                    !file.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
                    continue;

                string text = File.ReadAllText(file);
                Assert.DoesNotContain(forbiddenClass, text, StringComparison.Ordinal);
                Assert.DoesNotContain(forbiddenNamespace, text, StringComparison.Ordinal);
            }
        }

        [Fact]
        public void DeleteAfterPersistence_DoesNotResurrectInDirtySet_WhenNavigationCleared()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "ZirconDeleteInvariant-" + Guid.NewGuid().ToString("N")) + Path.DirectorySeparatorChar;
            try
            {
                using Session session = new Session(SessionMode.Both, tempDir, Path.Combine(tempDir, "Backup") + Path.DirectorySeparatorChar)
                {
                    BackUp = false
                };
                session.Initialize(typeof(ItemInfo).Assembly, typeof(AccountInfo).Assembly);
                PostgresPersistenceTests.BindSEnvirCollections(session);

                DBCollection<AccountInfo> accounts = session.GetCollection<AccountInfo>();
                DBCollection<CharacterInfo> chars = session.GetCollection<CharacterInfo>();

                AccountInfo acc = accounts.CreateNewObject();
                acc.EMailAddress = "owner@test.local";
                acc.Password = [1, 2];

                CharacterInfo ch = chars.CreateNewObject();
                ch.CharacterName = "Hero";
                ch.Account = acc;

                // Simulate first flush marking rows persisted
                _ = accounts.CaptureDelta(resetDirtyState: true);
                _ = chars.CaptureDelta(resetDirtyState: true);

                // Delete ch: Session.Delete clears ch.Account = null AFTER Collection.Delete(ch).
                // OnChanged must NOT re-add deleted ch into DirtyObjects!
                ch.Delete();

                var delta = chars.CaptureDelta(resetDirtyState: true);
                Assert.NotNull(delta);
                Assert.Empty(delta.Upserts);
                Assert.Single(delta.Deletes);
                Assert.Equal(ch.Index, delta.Deletes[0]);
            }
            finally
            {
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, recursive: true);
            }
        }
    }
}
