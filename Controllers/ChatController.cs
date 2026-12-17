using Microsoft.AspNetCore.Mvc;
using Website_BánNộiThất_XML.Models;
using Website_BánNộiThất_XML.Services;

namespace Website_BánNộiThất_XML.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ChatController : ControllerBase
{
    private readonly ChatbotService _chatbot;

    public ChatController(ChatbotService chatbot)
    {
        _chatbot = chatbot;
    }

    [HttpPost]
    public async Task<IActionResult> Post([FromBody] ChatRequest req)
    {
        var resp = await _chatbot.AskAsync(req?.Message ?? "");
        return Ok(resp);
    }
}
