using AutoMapper;
using JobTracking.ApplicationNew.Interfaces;
using JobTrackingSystem.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using JobTrackingSystem.ApplicationNew.Dtos;
using System.Linq;
using System;

namespace JobTrackingSystem.API.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class HotelController : ControllerBase
    {
        private readonly IHotelRepository _hotelRepository;
        private readonly IMapper _mapper;

        public HotelController(IHotelRepository hotelRepository, IMapper mapper)
        {
            _hotelRepository = hotelRepository;
            _mapper = mapper;
        }

        // GET: api/Hotel/public
        [HttpGet("public")]
        [AllowAnonymous]
        public async Task<ActionResult<List<HotelDto>>> GetAllPublic()
        {
            var hotels = await _hotelRepository.GetAllAsync();

            var hotelDtos = _mapper.Map<List<HotelDto>>(hotels);

            return Ok(hotelDtos);
        }

        // GET: api/Hotel/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<HotelDto>> GetById(int id)
        {
            var hotel = await _hotelRepository.GetByIdAsync(id);
            if (hotel == null) return NotFound();

            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

            if (userRole == "Admin" || (userRole == "Hotel" && hotel.UserId == userId) || userRole == "Customer")
            {
                var dto = _mapper.Map<HotelDto>(hotel);
                return Ok(dto);
            }

            return Forbid();
        }

        // POST: api/Hotel
        [HttpPost]
        public async Task<ActionResult> Create([FromBody] HotelCreateDto hotelDto)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

            if (userRole != "Hotel" && userRole != "Admin")
                return Forbid();

            var hotel = _mapper.Map<Hotel>(hotelDto);
            hotel.UserId = userId;

            await _hotelRepository.AddAsync(hotel);

            return CreatedAtAction(nameof(GetById), new { id = hotel.Id }, hotel);
        }

        // PUT: api/Hotel/{id}
        [HttpPut("{id}")]
        public async Task<ActionResult> Update(int id, [FromBody] UpdateHotelDto dto)
        {
            if (id != dto.Id)
                return BadRequest("Id mismatch");

            var existingHotel = await _hotelRepository.GetByIdAsync(id);
            if (existingHotel == null) return NotFound();

            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

            if (userRole != "Admin" && existingHotel.UserId != userId)
                return Forbid();

            _mapper.Map(dto, existingHotel);

            await _hotelRepository.UpdateAsync(existingHotel);
            return NoContent();
        }

        // DELETE: api/Hotel/{id}
        [HttpDelete("{id}")]
        public async Task<ActionResult> Delete(int id)
        {
            var existingHotel = await _hotelRepository.GetByIdAsync(id);
            if (existingHotel == null) return NotFound();

            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

            if (userRole != "Admin" && existingHotel.UserId != userId)
                return Forbid();

            await _hotelRepository.DeleteAsync(id);
            return NoContent();
        }

        // GET: api/Hotel/{hotelId}/rooms
        [HttpGet("{hotelId}/rooms")]
        public async Task<IActionResult> GetRoomsByHotel(int hotelId)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

            var hotel = await _hotelRepository.GetByIdAsync(hotelId);
            if (hotel == null) return NotFound("Hotel not found.");

            if (userRole != "Admin" && hotel.UserId != userId)
                return Forbid("You do not own this hotel.");

            var rooms = await _hotelRepository.GetRoomsByHotelIdAsync(hotelId);
            return Ok(rooms);
        }

        // POST: api/Hotel/{hotelId}/rooms
        [HttpPost("{hotelId}/rooms")]
        public async Task<IActionResult> AddRoomToHotel(int hotelId, [FromBody] RoomCreateDto dto)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

            var hotel = await _hotelRepository.GetByIdAsync(hotelId);
            if (hotel == null) return NotFound("Hotel not found.");

            if (userRole != "Admin" && hotel.UserId != userId)
                return Forbid("You do not own this hotel.");

            var room = new Room
            {
                HotelId = hotelId,
                RoomNumber = dto.RoomNumber,
                Capacity = dto.Capacity,
                PricePerNight = dto.PricePerNight,
                RoomType = dto.RoomType
            };

            await _hotelRepository.AddRoomAsync(room);
            return Ok(room);
        }

        // GET: api/Hotel/me
        [HttpGet("me")]
        [Authorize(Roles = "Hotel")]
        public async Task<IActionResult> GetMyHotel()
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
                if (userIdClaim == null)
                    return Unauthorized("UserId not found in token.");

                int userId = int.Parse(userIdClaim.Value);

                var hotel = await _hotelRepository.GetByUserIdAsync(userId);
                if (hotel == null || !hotel.Any())
                    return NotFound("Hotel not found for user.");

                var hotelDto = _mapper.Map<HotelDto>(hotel.First());
                return Ok(hotelDto);
            }
            catch (Exception ex)
            {
                Console.WriteLine("GetMyHotel hata: " + ex.Message);
                return StatusCode(500, "Internal server error: " + ex.Message);
            }
        }

    }
}
