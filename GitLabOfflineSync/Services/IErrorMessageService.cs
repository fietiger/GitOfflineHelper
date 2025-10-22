using System.Globalization;
using GitLabOfflineSync.Models;

namespace GitLabOfflineSync.Services
{
    /// <summary>
    /// 错误消息本地化服务接口
    /// </summary>
    public interface IErrorMessageService
    {
        /// <summary>
        /// 获取本地化的错误消息
        /// </summary>
        /// <param name="errorType">错误类型</param>
        /// <param name="culture">文化信息，为null时使用当前文化</param>
        /// <returns>本地化的错误消息</returns>
        string GetLocalizedMessage(ErrorType errorType, CultureInfo culture = null);

        /// <summary>
        /// 获取本地化的错误建议
        /// </summary>
        /// <param name="errorType">错误类型</param>
        /// <param name="culture">文化信息，为null时使用当前文化</param>
        /// <returns>本地化的错误建议</returns>
        string GetLocalizedSuggestion(ErrorType errorType, CultureInfo culture = null);

        /// <summary>
        /// 获取本地化的错误标题
        /// </summary>
        /// <param name="errorType">错误类型</param>
        /// <param name="culture">文化信息，为null时使用当前文化</param>
        /// <returns>本地化的错误标题</returns>
        string GetLocalizedTitle(ErrorType errorType, CultureInfo culture = null);

        /// <summary>
        /// 格式化错误消息，包含上下文信息
        /// </summary>
        /// <param name="exception">异常对象</param>
        /// <param name="culture">文化信息，为null时使用当前文化</param>
        /// <returns>格式化的错误消息</returns>
        string FormatErrorMessage(GitLabSyncException exception, CultureInfo culture = null);

        /// <summary>
        /// 设置当前语言
        /// </summary>
        /// <param name="culture">文化信息</param>
        void SetCurrentCulture(CultureInfo culture);

        /// <summary>
        /// 获取支持的语言列表
        /// </summary>
        /// <returns>支持的文化信息列表</returns>
        CultureInfo[] GetSupportedCultures();
    }
}