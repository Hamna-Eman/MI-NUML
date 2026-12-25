using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiNuml.Models;
using MiNuml.Services;

namespace MiNuml.Controllers;

[Authorize(Roles = Roles.MedicalOfficer)]   // only the Medical Officer can use the chatbot
public class ChatController(ChatService chat, ILogger<ChatController> log) : Controller
{
    [HttpPost]
    public async Task<IActionResult> Ask([FromBody] List<ChatTurn> turns)
    {
        if (turns is not { Count: > 0 } || turns.Any(t => string.IsNullOrWhiteSpace(t.Text)) || turns[^1].Text.Length > 500)
            return BadRequest();
        try
        {
            return Json(new { answer = await chat.AskAsync(turns) });
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Chatbot failed");
            return Json(new { answer = "Sorry, the assistant is not available right now." });
        }
    }
}
