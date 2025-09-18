using JobTracking.ApplicationNew.Interfaces;
using JobTrackingSystem.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Threading.Tasks;
using JobTracking.ApplicationNew.Features.Bookings.Commands;
using MediatR;

namespace JobTrackingSystem.API.Controllers
{
    [ApiController]
    [Authorize]

    [Route("api/[controller]")]
    public class BookingController : ControllerBase
    {
        private readonly IBookingRepository _bookingRepository;

        public BookingController(IBookingRepository bookingRepository)
        {
            _bookingRepository = bookingRepository;
        }

        [HttpGet]
        public async Task<ActionResult<List<Booking>>> GetAll([FromQuery] int? hotelId = null)
        {
            List<Booking> bookings;

            if (hotelId.HasValue)
            {
                bookings = await _bookingRepository.GetByHotelIdAsync(hotelId.Value);
            }
            else
            {
                bookings = await _bookingRepository.GetAllAsync();
            }

            return Ok(bookings);
        }


        [HttpPut("UpdateStatus")]
        public async Task<IActionResult> UpdateStatus([FromBody] UpdateBookingStatusCommand command, [FromServices] IMediator mediator)
        {
            var result = await mediator.Send(command);
            if (!result)
                return NotFound("Booking bulunamadı.");

            return Ok("Durum başarıyla güncellendi.");
        }


        [HttpGet("{id}")]
        public async Task<ActionResult<Booking>> GetById(int id)
        {
            var booking = await _bookingRepository.GetByIdAsync(id);
            if (booking == null)
                return NotFound();
            return Ok(booking);
        }

        
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] Booking booking)
        {
            // Navigation property'leri sıfırla (EF zaten id'leri kullanacak)
            booking.Customer = null;
            booking.Room = null;

            await _bookingRepository.AddAsync(booking);
            return CreatedAtAction(nameof(GetById), new { id = booking.Id }, booking);
        }


        [HttpPut("{id}")]
        public async Task<ActionResult> Update(int id, Booking booking)
        {
            if (id != booking.Id)
                return BadRequest("Id mismatch");

            await _bookingRepository.UpdateAsync(booking);
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<ActionResult> Delete(int id)
        {
            await _bookingRepository.DeleteAsync(id);
            return NoContent();
        }
    }
}
