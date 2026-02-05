using AutoMapper;
using BookLibraryCleanArchitecture.Application.Entities.DataTransferObjects;
using BookLibraryCleanArchitecture.Application.Users.Queries;
using CSharpFunctionalExtensions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BookLibraryCleanArchitecture.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Administrator")]
    public class UsersController : ControllerBase
    {
        private readonly IMapper _mapper;
        private readonly IMediator _mediator;
        private readonly ILogger<UsersController> _loggerService;

        public UsersController(IMapper mapper, IMediator mediator, ILogger<UsersController> loggerService)
        {
            _mapper = mapper;
            _mediator = mediator;
            _loggerService = loggerService;
        }

        [HttpGet("getUsersAsync")]
        [ProducesResponseType(typeof(IEnumerable<UserDto>), statusCode: StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAllAsync()
        {
            _loggerService.LogDebug("Start:UsersController-GetAllAsync");
            var query = new GetUsersListAsyncQuery();
            var users = await _mediator.Send(query);
            _loggerService.LogDebug("End UsersController-GetAllAsync");
            if (users.IsSuccess)
                return Ok(users.Value);

            return BadRequest(users.Error);
        }
    }
}
