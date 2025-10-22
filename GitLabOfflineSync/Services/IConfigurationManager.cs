using System.Threading.Tasks;
using GitLabOfflineSync.Models;

namespace GitLabOfflineSync.Services
{
    public interface IConfigurationManager
    {
        Task<AppConfiguration> LoadConfigurationAsync();
        Task SaveConfigurationAsync(AppConfiguration config);
        Task<bool> ValidateRepositoryPathAsync(string path);
        Task<bool> ValidateGitLabUrlAsync(string url);
    }
}