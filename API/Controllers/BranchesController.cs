using Microsoft.AspNetCore.Authorization;
using Shared.Constants;
using Application.DTOs.Commons;
using Application.DTOs.Identites;
using Application.Interfaces;
using Microsoft.AspNetCore.JsonPatch.SystemTextJson;
using Microsoft.AspNetCore.Mvc;
using Infrastructure.Context.Repositories;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class BranchesController : BaseController
    {
        private readonly IBranchService _branchService;

        public BranchesController(IBranchService branchService)
        {
            _branchService = branchService;
        }

        [Authorize(Policy = Permissions.BranchRead)]
        [HttpGet]
        public IActionResult GetAll([FromQuery]BranchQueryParameters parameters)
        {
            var result = _branchService.GetAll(parameters);
            return ToActionResult(result);
        }

        [Authorize(Policy = Permissions.BranchRead)]
        [HttpGet("{id:int}")]
        public IActionResult GetById([FromRoute] int id)
        {
            var result = _branchService.GetById(id);
            return ToActionResult(result);
        }

        [Authorize(Policy = Permissions.BranchWrite)]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateBranchDto model)
        {
            var result = await _branchService.CreateAsync(model);
            return ToActionResult(result);
        }

        [Authorize(Policy = Permissions.BranchWrite)]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update([FromRoute] int id, [FromBody] CreateBranchDto model)
        {
            var result = await _branchService.UpdateAsync(id, model);
            return ToActionResult(result);
        }

        // Body: [ { "op": "replace", "path": "/creator", "value": "admin" } ]
        [Authorize(Policy = Permissions.BranchWrite)]
        [HttpPatch("{id:int}")]
        [Consumes("application/json-patch+json", "application/json")]
        public async Task<IActionResult> Patch([FromRoute] int id, [FromBody] JsonPatchDocument<CreateBranchDto> patch)
        {
            var result = await _branchService.PatchAsync(id, patch);
            return ToActionResult(result);
        }

        [Authorize(Policy = Permissions.BranchDelete)]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete([FromRoute] int id)
        {
            var result = await _branchService.SoftDelete(id);
            return ToActionResult(result);
        }
        [Authorize(Policy = Permissions.BranchRead)]
        [HttpGet("options")]
        public IActionResult GetOptions()
        {
            var result = _branchService.GetAllOptions();
            return ToActionResult(result);
        }
    }
}
