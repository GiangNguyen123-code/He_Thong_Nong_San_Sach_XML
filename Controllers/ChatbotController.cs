using Microsoft.AspNetCore.Mvc;
using WebBanNongSanXML.Models;
using WebBanNongSanXML.Services;

namespace WebBanNongSanXML.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ChatbotController : ControllerBase
{
    private readonly ChatbotService _chatbot;

    public ChatbotController(ChatbotService chatbot)
    {
        _chatbot = chatbot;
    }

    [HttpPost("ask")]
    public ActionResult<ChatbotResponse> Ask([FromBody] ChatbotRequest request)
    {
        var response = _chatbot.Ask(request?.Message ?? string.Empty);
        return Ok(response);
    }
}
