using AutoMapper;
using JobTracking.ApplicationNew.DTOs;
using JobTracking.ApplicationNew.Interfaces;
using JobTrackingSystem.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace JobTrackingSystem.API.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class RoomController : ControllerBase
    {
        private readonly IRoomRepository _roomRepository;
        private readonly IMapper _mapper;

        public RoomController(IRoomRepository roomRepository, IMapper mapper)
        {
            _roomRepository = roomRepository;
            _mapper = mapper;
        }



        [HttpGet]
        public async Task<ActionResult<List<RoomDto>>> GetAll([FromQuery] int? hotelId)
        {
            try
            {
                var rooms = hotelId.HasValue
                    ? await _roomRepository.GetByHotelIdAsync(hotelId.Value)
                    : await _roomRepository.GetAllAsync();

                // null ya da boş liste kontrolü
                if (rooms == null || !rooms.Any())
                    return Ok(new List<RoomDto>()); // boş liste dön

                var roomsDto = _mapper.Map<List<RoomDto>>(rooms);
                return Ok(roomsDto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }




        [HttpGet("{id}")]
        public async Task<ActionResult<RoomDto>> GetById(int id)
        {
            var room = await _roomRepository.GetByIdAsync(id);
            if (room == null)
                return NotFound();

            var roomDto = _mapper.Map<RoomDto>(room);
            return Ok(roomDto);
        }

        [HttpPost]
        public async Task<ActionResult> Create(RoomCreateDto roomCreateDto)
        {
            var room = _mapper.Map<Room>(roomCreateDto);
            await _roomRepository.AddAsync(room);
            return CreatedAtAction(nameof(GetById), new { id = room.Id }, roomCreateDto);
        }

        [HttpPut("{id}")]
        public async Task<ActionResult> Update(int id, RoomUpdateDto roomUpdateDto)
        {
            if (id <= 0)
                return BadRequest("Invalid id");

            // Veritabanından mevcut oda nesnesini al
            var existingRoom = await _roomRepository.GetByIdAsync(id);
            if (existingRoom == null)
                return NotFound();

            // Gelen DTO'daki alanlarla mevcut nesneyi güncelle
            _mapper.Map(roomUpdateDto, existingRoom);

            // ID zaten mevcutRoom'da, değişmesine gerek yok
            // Eğer gerekirse burada set edilebilir:
            existingRoom.Id = id;

            await _roomRepository.UpdateAsync(existingRoom);

            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<ActionResult> Delete(int id)
        {
            await _roomRepository.DeleteAsync(id);
            return NoContent();
        }


    }
}
