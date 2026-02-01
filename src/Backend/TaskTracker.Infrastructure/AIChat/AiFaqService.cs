using Microsoft.KernelMemory;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using TaskTracker.Application.Interfaces.AIChat;

namespace TaskTracker.Infrastructure.AIChat;

public class AiFaqService : IAiFaqService
{
    private readonly IKernelMemory _memory;

    public AiFaqService(IKernelMemory memory)
    {
        _memory = memory;
    }

    public async Task<string> AskAsync(string question)
    {
        var answer = await _memory.AskAsync(question);

        if (answer.NoResult)
        {
            return "I apologize, I can not help you with this request. Try asking something regarding TaskTracker.";
        }

        return answer.Result;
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
