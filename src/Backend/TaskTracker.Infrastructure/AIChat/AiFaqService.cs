using Microsoft.KernelMemory;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using TaskTracker.Application.Interfaces.AIChat;
using TaskTracker.Application.Interfaces.Redis;
using TaskTracker.Domain.DTOs.AiChat;

namespace TaskTracker.Infrastructure.AIChat;

public class AiFaqService : IAiFaqService
{
    private readonly IKernelMemory _memory;
    private readonly ICacheService _cacheService;

    public AiFaqService(IKernelMemory memory, ICacheService cacheService)
    {
        _memory = memory;
        _cacheService = cacheService;
    }

    public async Task<string> AskAsync(int userId, string question)
    {
        string key = $"chat:{userId}";
        var history = await GetChatHistoryAsync(userId);

        history.Add(new AiChatMessageDto()
        {
            Content = question,
            CreatedAt = DateTime.UtcNow,
            IsUserMessage = true
        });

        if (history.Count > 20)
        {
            history = history.TakeLast(50).ToList();
        }
            
        var answer = await _memory.AskAsync(question);

        if (answer.NoResult)
        {
            history.Add(new AiChatMessageDto()
            {
                Content = "I apologize, I can not help you with this request. Try asking something regarding TaskTracker.",
                CreatedAt = DateTime.UtcNow,
                IsUserMessage = false
            });

            await _cacheService.SetAsync(key, history, TimeSpan.FromMinutes(5));

            return "I apologize, I can not help you with this request. Try asking something regarding TaskTracker.";
        }

        history.Add(new AiChatMessageDto()
        {
            Content = answer.Result,
            CreatedAt = DateTime.UtcNow,
            IsUserMessage = false
        });

        await _cacheService.SetAsync(key, history, TimeSpan.FromMinutes(5));

        return answer.Result;
    }

    public async Task<List<AiChatMessageDto>> GetChatHistoryAsync(int userId)
    {
        string key = $"chat:{userId}";
        var history = await _cacheService.GetAsync<List<AiChatMessageDto>>(key);
        return history?.ToList() ?? [];
    }

    public async Task SeedFaqTestDataAsync()
    {
        var fileName = "FAQ.md";
        var filePath = Path.Combine(AppContext.BaseDirectory, "Data", fileName);

        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"FAQ file was not found at {filePath}");
        }

        await _memory.ImportDocumentAsync(filePath, documentId: "faq_v1");
    }
}
