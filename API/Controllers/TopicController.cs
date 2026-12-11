using Shared.Constants;
using API.Security;
using Application.DTOs;
using Application.DTOs.Commons;
using Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Results;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TopicsController : BaseController
    {
        private readonly ITopicService _topicService;

        public TopicsController(ITopicService topicService)
        {
            _topicService = topicService;
        }

        [Authorize(AuthenticationSchemes = BoothAuthDefaults.BoothOrUser, Policy = Permissions.TopicRead)]
        [HttpGet]
        public IActionResult GetAll([FromQuery] TopicQueryParameters parameters)
        {
            var result = _topicService.GetAll(parameters);
            return ToActionResult(result);
        }

        [Authorize(Policy = Permissions.TopicRead)]
        [HttpGet("options")]
        public IActionResult GetOptions()
        {
            var result = _topicService.GetAllOptions();
            return ToActionResult(result);
        }

        [Authorize(AuthenticationSchemes = BoothAuthDefaults.BoothOrUser, Policy = Permissions.TopicRead)]
        [HttpGet("{id:int}")]
        public IActionResult GetById([FromRoute] int id)
        {
            var result = _topicService.GetById(id);
            return ToActionResult(result);
        }

        [Authorize(Policy = Permissions.TopicWrite)]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateTopicDto model)
        {
            var result = await _topicService.CreateAsync(model);
            return ToActionResult(result);
        }
        
        [Authorize(Policy = Permissions.TopicWrite)]
        [HttpPut("{topicId:int}")]
        public async Task<IActionResult> Update([FromRoute] int topicId, [FromBody] CreateTopicDto dto)
        {
            var result = await _topicService.UpdateAsync(topicId, dto);
            return ToActionResult(result);
        }
        
        [Authorize(Policy = Permissions.TopicDelete)]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete([FromRoute] int id)
        {
            var result = await _topicService.SoftDelete(id);
            return ToActionResult(result);
        }
    }
}