
using Manutenção_Windows.Controls;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Data.SQLite;

/**
 *
 * @author Daniel Arantes Telles
 */

namespace Manutenção_Windows.Services
{
    public class BrowserCleanupService
    {
        public class CleanupResult
        {
            public int FilesDeleted { get; set; }
            public int DirectoriesDeleted { get; set; }
            public long BytesFreed { get; set; }
            public int RecordsDeleted { get; set; }

            public List<string> Errors { get; set; } =
                new List<string>();

            public string BlockedReason { get; set; }

            public bool Blocked =>
                !string.IsNullOrEmpty(BlockedReason);

            public bool Success =>
                !Blocked && Errors.Count == 0;
        }

        private class CleanupCategories
        {
            public bool CacheNavegacao { get; set; }
            public bool CacheGpu { get; set; }
            public bool CacheCodigo { get; set; }
            public bool Historico { get; set; }
            public bool CookiesDadosSites { get; set; }
            public bool Sessoes { get; set; }
        }


        public Task<CleanupResult> CleanAsync(
            List<BrowserCleanupSelectionItem> selectedItems)
        {
            return Task.Run(() => Clean(selectedItems));
        }


        private bool NavegadorEstaEmExecucao(string processName)
        {
            Process[] processos =
                Process.GetProcessesByName(processName);

            try
            {
                return processos.Length > 0;
            }
            finally
            {
                foreach (Process processo in processos)
                    processo.Dispose();
            }
        }
        private CleanupResult Clean(
            List<BrowserCleanupSelectionItem> selectedItems)
        {
            CleanupResult result = new CleanupResult();

            if (selectedItems == null || selectedItems.Count == 0)
            {
                result.BlockedReason =
                    "Nenhuma categoria foi selecionada.";

                return result;
            }

            // Categorias disponíveis para limpeza.
            string[] categoriasPermitidas =
            {
    "Cache de navegação",
    "Cache de GPU",
    "Cache de código",
    "Histórico de navegação e downloads",
    "Cookies e dados de sites",
    "Sessões"
};

            foreach (var item in selectedItems)
            {
                if (!categoriasPermitidas.Any(c =>
                    c.Equals(
                        item.CategoryName,
                        StringComparison.OrdinalIgnoreCase)))
                {
                    result.BlockedReason =
                        "Categoria não reconhecida: " + item.CategoryName;

                    return result;
                }
            }



            // Verifica todos os navegadores selecionados antes
            // de começar qualquer exclusão.
            foreach (string browser in selectedItems
                .Select(x => x.BrowserName)
                .Distinct(StringComparer.OrdinalIgnoreCase))
            {
                string processName = ObterNomeProcesso(browser);

                if (processName == null)
                {
                    result.BlockedReason =
                        "Navegador não reconhecido: " + browser;

                    return result;
                }

                if (NavegadorEstaEmExecucao(processName))
                {
                    result.BlockedReason =
                        browser + " ainda está em execução.\n\n" +
                        "Feche completamente o navegador, inclusive " +
                        "processos em segundo plano, e tente novamente.";

                    return result;
                }
            }

            string localAppData =
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData);

            string roamingAppData =
                Environment.GetFolderPath(
                    Environment.SpecialFolder.ApplicationData);

            foreach (string browser in selectedItems
                .Select(x => x.BrowserName)
                .Distinct(StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    CleanupCategories categorias = new CleanupCategories
                    {
                        CacheNavegacao = CategoriaSelecionada(
                            selectedItems, browser, "Cache de navegação"),

                        CacheGpu = CategoriaSelecionada(
                            selectedItems, browser, "Cache de GPU"),

                        CacheCodigo = CategoriaSelecionada(
                            selectedItems, browser, "Cache de código"),

                        Historico = CategoriaSelecionada(
                            selectedItems, browser, "Histórico de navegação e downloads"),

                        CookiesDadosSites = CategoriaSelecionada(
                            selectedItems, browser, "Cookies e dados de sites"),

                        Sessoes = CategoriaSelecionada(
                            selectedItems, browser, "Sessões")
                    };

                    if (browser.Equals(
                        "Microsoft Edge",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        string basePath = Path.Combine(
                            localAppData,
                            "Microsoft",
                            "Edge",
                            "User Data");

                        LimparPerfisChromium(basePath, categorias, result);
                    }
                    else if (browser.Equals(
                        "Google Chrome",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        string basePath = Path.Combine(
                            localAppData,
                            "Google",
                            "Chrome",
                            "User Data");

                        LimparPerfisChromium(basePath, categorias, result);
                    }
                    else if (browser.Equals(
                        "Mozilla Firefox",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        string roamingProfiles = Path.Combine(
                            roamingAppData,
                            "Mozilla",
                            "Firefox",
                            "Profiles");

                        string localProfiles = Path.Combine(
                            localAppData,
                            "Mozilla",
                            "Firefox",
                            "Profiles");

                        LimparPerfisFirefox(
                            roamingProfiles,
                            localProfiles,
                            categorias,
                            result);
                    }
                }
                catch (Exception ex)
                {
                    result.Errors.Add(browser + ": " + ex.Message);
                }
            }

            return result;
        }

        private bool CategoriaSelecionada(
    List<BrowserCleanupSelectionItem> items,
    string browser,
    string category)
        {
            return items.Any(x =>
                x.BrowserName.Equals(
                    browser,
                    StringComparison.OrdinalIgnoreCase) &&
                x.CategoryName.Equals(
                    category,
                    StringComparison.OrdinalIgnoreCase));
        }

        private string ObterNomeProcesso(string browser)
        {
            if (browser.Equals(
                "Microsoft Edge",
                StringComparison.OrdinalIgnoreCase))
                return "msedge";

            if (browser.Equals(
                "Google Chrome",
                StringComparison.OrdinalIgnoreCase))
                return "chrome";

            if (browser.Equals(
                "Mozilla Firefox",
                StringComparison.OrdinalIgnoreCase))
                return "firefox";

            return null;
        }

        private void LimparPerfisChromium(
            string userDataPath,
            CleanupCategories categorias,
            CleanupResult result)
        {
            if (!Directory.Exists(userDataPath))
                return;

            foreach (string profile in ObterPerfisChromium(userDataPath))
            {
                // Cache de navegação
                if (categorias.CacheNavegacao)
                {
                    LimparConteudoDiretorio(
                        Path.Combine(profile, "Cache"), result);

                    LimparConteudoDiretorio(
                        Path.Combine(profile, "Network", "Cache"), result);
                }

                // Cache de GPU
                if (categorias.CacheGpu)
                {
                    LimparConteudoDiretorio(
                        Path.Combine(profile, "GPUCache"), result);

                    LimparConteudoDiretorio(
                        Path.Combine(profile, "GrShaderCache"), result);

                    LimparConteudoDiretorio(
                        Path.Combine(profile, "DawnCache"), result);
                }

                // Cache de código
                if (categorias.CacheCodigo)
                {
                    LimparConteudoDiretorio(
                        Path.Combine(profile, "Code Cache"), result);
                }

                // Histórico de navegação e downloads
                if (categorias.Historico)
                {
                    LimparArquivoComSidecars(
                        Path.Combine(profile, "History"), result);
                }

                // Cookies e dados de sites
                if (categorias.CookiesDadosSites)
                {
                    LimparArquivoComSidecars(
                        Path.Combine(profile, "Network", "Cookies"), result);

                    LimparArquivoComSidecars(
                        Path.Combine(profile, "Cookies"), result);

                    LimparConteudoDiretorio(
                        Path.Combine(profile, "Local Storage"), result);

                    LimparConteudoDiretorio(
                        Path.Combine(profile, "IndexedDB"), result);

                    LimparConteudoDiretorio(
                        Path.Combine(
                            profile, "Service Worker", "CacheStorage"),
                        result);
                }

                // Sessões
                if (categorias.Sessoes)
                {
                    LimparConteudoDiretorio(
                        Path.Combine(profile, "Sessions"), result);

                    LimparConteudoDiretorio(
                        Path.Combine(profile, "Session Storage"), result);
                }
            }
        }

        private List<string> ObterPerfisChromium(string userDataPath)
        {
            List<string> profiles = new List<string>();

            try
            {
                foreach (string directory in
                    Directory.GetDirectories(userDataPath))
                {
                    try
                    {
                        if ((File.GetAttributes(directory) &
                            FileAttributes.ReparsePoint) != 0)
                            continue;

                        string name = Path.GetFileName(directory);

                        bool isProfile =
                            name.Equals(
                                "Default",
                                StringComparison.OrdinalIgnoreCase) ||
                            name.Equals(
                                "Guest Profile",
                                StringComparison.OrdinalIgnoreCase) ||
                            name.StartsWith(
                                "Profile ",
                                StringComparison.OrdinalIgnoreCase);

                        if (isProfile)
                            profiles.Add(directory);
                    }
                    catch (UnauthorizedAccessException)
                    {
                    }
                    catch (IOException)
                    {
                    }
                }
            }
            catch (UnauthorizedAccessException)
            {
            }
            catch (IOException)
            {
            }

            return profiles;
        }

        private void LimparPerfisFirefox(
            string roamingProfilesPath,
            string localProfilesPath,
            CleanupCategories categorias,
            CleanupResult result)
        {
            if (!Directory.Exists(roamingProfilesPath))
                return;

            try
            {
                foreach (string profile in
                    Directory.GetDirectories(roamingProfilesPath))
                {
                    // Não percorre perfis que sejam links ou junctions.
                    if ((File.GetAttributes(profile) &
                        FileAttributes.ReparsePoint) != 0)
                        continue;

                    string profileName = Path.GetFileName(profile);

                    // Histórico de navegação e downloads
                    if (categorias.Historico)
                    {
                        LimparHistoricoFirefox(
                            Path.Combine(profile, "places.sqlite"),
                            result);
                    }

                    string localProfile = Path.Combine(
                        localProfilesPath,
                        profileName);

                    // Cache de navegação
                    if (categorias.CacheNavegacao)
                    {
                        LimparConteudoDiretorio(
                            Path.Combine(localProfile, "cache2"), result);
                    }

                    // Cache de GPU
                    if (categorias.CacheGpu)
                    {
                        LimparConteudoDiretorio(
                            Path.Combine(localProfile, "shader-cache"), result);
                    }

                    // Cache de código
                    if (categorias.CacheCodigo)
                    {
                        LimparConteudoDiretorio(
                            Path.Combine(profile, "startupCache"), result);
                    }

                 

                    // Cookies e dados de sites
                    if (categorias.CookiesDadosSites)
                    {
                        LimparArquivoComSidecars(
                            Path.Combine(profile, "cookies.sqlite"), result);

                        LimparConteudoDiretorio(
                            Path.Combine(profile, "storage", "default"), result);

                        LimparArquivoComSidecars(
                            Path.Combine(profile, "webappsstore.sqlite"), result);
                    }

                    // Sessões
                    if (categorias.Sessoes)
                    {
                        LimparConteudoDiretorio(
                            Path.Combine(profile, "sessionstore-backups"), result);

                        LimparArquivoComSidecars(
                            Path.Combine(profile, "sessionstore.jsonlz4"), result);
                    }
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                result.Errors.Add("Firefox: " + ex.Message);
            }
            catch (IOException ex)
            {
                result.Errors.Add("Firefox: " + ex.Message);
            }
        }



        private void LimparHistoricoFirefox(
            string databasePath,
            CleanupResult result)
        {
            if (!File.Exists(databasePath))
                return;

            try
            {
                // Não abre bancos que sejam links simbólicos.
                if ((File.GetAttributes(databasePath) &
                    FileAttributes.ReparsePoint) != 0)
                {
                    result.Errors.Add(
                        "Banco Firefox ignorado por ser um link: " +
                        databasePath);

                    return;
                }

                string connectionString =
                    $"Data Source={databasePath};Version=3;";

                using (SQLiteConnection connection =
                    new SQLiteConnection(connectionString))
                {
                    connection.Open();

                    using (SQLiteTransaction transaction =
                        connection.BeginTransaction())
                    {
                        int registrosExcluidos = 0;

                        // Histórico de navegação.
                        if (TabelaExiste(
                            connection,
                            transaction,
                            "moz_historyvisits"))
                        {
                            registrosExcluidos += ExecutarDelete(
                                connection,
                                transaction,
                                "DELETE FROM moz_historyvisits;");
                        }

                        // Histórico digitado na barra de endereços.
                        if (TabelaExiste(
                            connection,
                            transaction,
                            "moz_inputhistory"))
                        {
                            registrosExcluidos += ExecutarDelete(
                                connection,
                                transaction,
                                "DELETE FROM moz_inputhistory;");
                        }

                        // Registros de downloads.
                        if (TabelaExiste(
                            connection,
                            transaction,
                            "moz_annos") &&
                            TabelaExiste(
                            connection,
                            transaction,
                            "moz_anno_attributes"))
                        {
                            registrosExcluidos += ExecutarDelete(
                                connection,
                                transaction,
                                @"
                        DELETE FROM moz_annos
                        WHERE anno_attribute_id IN
                        (
                            SELECT id
                            FROM moz_anno_attributes
                            WHERE name IN
                            (
                                'downloads/destinationFileURI',
                                'downloads/metaData',
                                'downloads/destinationFileName'
                            )
                        );");
                        }

                        // Confirma todas as alterações juntas.
                        transaction.Commit();

                        result.RecordsDeleted += registrosExcluidos;
                    }
                }
            }
            catch (Exception ex)
            {
                result.Errors.Add(
                    "Histórico do Firefox (" +
                    Path.GetFileName(Path.GetDirectoryName(databasePath)) +
                    "): " + ex.Message);
            }
        }

        private bool TabelaExiste(
            SQLiteConnection connection,
            SQLiteTransaction transaction,
            string tableName)
        {
            using (SQLiteCommand command = new SQLiteCommand(
                @"SELECT COUNT(*)
          FROM sqlite_master
          WHERE type = 'table'
          AND name = @tableName;",
                connection,
                transaction))
            {
                command.Parameters.AddWithValue(
                    "@tableName",
                    tableName);

                return Convert.ToInt32(command.ExecuteScalar()) > 0;
            }
        }

        private int ExecutarDelete(
            SQLiteConnection connection,
            SQLiteTransaction transaction,
            string sql)
        {
            using (SQLiteCommand command = new SQLiteCommand(
                sql,
                connection,
                transaction))
            {
                return command.ExecuteNonQuery();
            }
        }


        private void LimparArquivoComSidecars(
    string filePath,
    CleanupResult result)
        {
            string[] arquivos =
            {
        filePath,
        filePath + "-wal",
        filePath + "-shm"
    };

            foreach (string arquivo in arquivos)
            {
                try
                {
                    if (!File.Exists(arquivo))
                        continue;

                    FileAttributes attributes = File.GetAttributes(arquivo);

                    // Nunca exclui links simbólicos.
                    if ((attributes & FileAttributes.ReparsePoint) != 0)
                    {
                        result.Errors.Add(
                            "Arquivo de link ignorado: " + arquivo);

                        continue;
                    }

                    long tamanho = new FileInfo(arquivo).Length;

                    if ((attributes & FileAttributes.ReadOnly) != 0)
                    {
                        File.SetAttributes(
                            arquivo,
                            attributes & ~FileAttributes.ReadOnly);
                    }

                    File.Delete(arquivo);

                    result.FilesDeleted++;
                    result.BytesFreed += tamanho;
                }
                catch (Exception ex) when (
                    ex is UnauthorizedAccessException ||
                    ex is IOException ||
                    ex is System.Security.SecurityException)
                {
                    result.Errors.Add(arquivo + ": " + ex.Message);
                }
            }
        }


        // Limpa o conteúdo, mas preserva a pasta raiz do cache.
        private void LimparConteudoDiretorio(
            string directoryPath,
            CleanupResult result)
        {
            if (!Directory.Exists(directoryPath))
                return;

            try
            {
                if ((File.GetAttributes(directoryPath) &
                    FileAttributes.ReparsePoint) != 0)
                {
                    result.Errors.Add(
                        "Pasta ignorada por ser um link: " +
                        directoryPath);

                    return;
                }

                LimparDiretorioRecursivo(
                    directoryPath,
                    true,
                    result);
            }
            catch (UnauthorizedAccessException ex)
            {
                result.Errors.Add(
                    directoryPath + ": " + ex.Message);
            }
            catch (IOException ex)
            {
                result.Errors.Add(
                    directoryPath + ": " + ex.Message);
            }
        }

        private void LimparDiretorioRecursivo(
            string directoryPath,
            bool isRoot,
            CleanupResult result)
        {
            string[] entries;

            try
            {
                entries = Directory.GetFileSystemEntries(directoryPath);
            }
            catch (Exception ex) when (
                ex is UnauthorizedAccessException ||
                ex is IOException ||
                ex is System.Security.SecurityException)
            {
                result.Errors.Add(
                    directoryPath + ": " + ex.Message);

                return;
            }

            foreach (string entry in entries)
            {
                try
                {
                    FileAttributes attributes =
                        File.GetAttributes(entry);

                    bool isDirectory =
                        (attributes & FileAttributes.Directory) != 0;

                    bool isReparsePoint =
                        (attributes & FileAttributes.ReparsePoint) != 0;

                    // Não percorre junctions nem links simbólicos.
                    if (isDirectory && isReparsePoint)
                    {
                        result.Errors.Add(
                            "Pasta de link ignorada: " + entry);

                        continue;
                    }

                    if (isDirectory)
                    {
                        LimparDiretorioRecursivo(
                            entry,
                            false,
                            result);

                        try
                        {
                            if (Directory.Exists(entry) &&
                                Directory.GetFileSystemEntries(entry).Length == 0)
                            {
                                Directory.Delete(entry, false);
                                result.DirectoriesDeleted++;
                            }
                        }
                        catch (Exception ex) when (
                            ex is UnauthorizedAccessException ||
                            ex is IOException ||
                            ex is System.Security.SecurityException)
                        {
                            result.Errors.Add(
                                entry + ": " + ex.Message);
                        }
                    }
                    else
                    {
                        long fileSize = 0;

                        try
                        {
                            fileSize = new FileInfo(entry).Length;

                            if ((attributes & FileAttributes.ReadOnly) != 0)
                            {
                                File.SetAttributes(
                                    entry,
                                    attributes & ~FileAttributes.ReadOnly);
                            }

                            File.Delete(entry);

                            result.FilesDeleted++;
                            result.BytesFreed += fileSize;
                        }
                        catch (Exception ex) when (
                            ex is UnauthorizedAccessException ||
                            ex is IOException ||
                            ex is System.Security.SecurityException)
                        {
                            result.Errors.Add(
                                entry + ": " + ex.Message);
                        }
                    }
                }
                catch (Exception ex) when (
                    ex is UnauthorizedAccessException ||
                    ex is IOException ||
                    ex is System.Security.SecurityException)
                {
                    result.Errors.Add(
                        entry + ": " + ex.Message);
                }
            }

            // A raiz do cache nunca é removida.
            // Somente as subpastas vazias são removidas.
        }
    }
}
