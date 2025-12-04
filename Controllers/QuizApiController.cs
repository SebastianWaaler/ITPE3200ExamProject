using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using QuizApp.Data.Repositories.Interfaces;
using QuizApp.Models;
using Microsoft.Extensions.Logging;

namespace QuizApp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class QuizApiController : ControllerBase
    {
        private readonly IQuizRepository _quizzes;
        private readonly ILogger<QuizApiController> _logger;

        public QuizApiController(IQuizRepository quizzes, ILogger<QuizApiController> logger)
        {
            _quizzes = quizzes;
            _logger = logger;
        }

        // Public quiz list
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAll()
        {
            try
            {
                var quizzes = await _quizzes.GetAllAsync();

                var dto = quizzes.Select(q => new
                {
                    quizId = q.QuizId,
                    title = q.Title,
                    description = q.Description
                });

                return Ok(dto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading quizzes");
                return StatusCode(500, "An error occurred while loading quizzes.");
            }
        }

        // Anyone logged in can take quizzes
        [HttpGet("{id}")]
        [Authorize]
        public async Task<IActionResult> Get(int id)
        {
            try
            {
                var quiz = await _quizzes.GetByIdAsync(id);
                if (quiz == null)
                    return NotFound();

                return Ok(new
                {
                    quizId = quiz.QuizId,
                    title = quiz.Title,
                    description = quiz.Description,
                    questions = quiz.Questions.Select(q => new
                    {
                        id = q.Id,
                        text = q.Text,
                        points = q.Points,
                        options = q.Options.Select(o => new
                        {
                            id = o.Id,
                            text = o.Text,
                            isCorrect = o.IsCorrect
                        })
                    })
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading quiz {QuizId}", id);
                return StatusCode(500, "An error occurred while loading the quiz.");
            }
        }

        // Create a quiz (Admin only)
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create([FromBody] Quiz quiz)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                await _quizzes.AddAsync(quiz);

                return Ok(new
                {
                    quizId = quiz.QuizId,
                    title = quiz.Title,
                    description = quiz.Description
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating quiz");
                return StatusCode(500, new { message = "Failed to create quiz" });
            }
        }


        // Update quiz (Admin only)
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Update(int id, [FromBody] Quiz quiz)
        {
            try
            {
                var existing = await _quizzes.GetByIdAsync(id);
                if (existing == null)
                    return NotFound();

                existing.Title = quiz.Title;
                existing.Description = quiz.Description;

                await _quizzes.UpdateAsync(existing);

                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating quiz {QuizId}", id);
                return StatusCode(500, new { message = "Failed to update quiz" });
            }
        }

        // Delete quiz (Admin only)
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                if (!await _quizzes.ExistsAsync(id))
                    return NotFound();

                await _quizzes.DeleteAsync(id);

                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting quiz {QuizId}", id);
                return StatusCode(500, new { message = $"Failed to delete quiz {id}" });
            }
        }

        
    }
}
