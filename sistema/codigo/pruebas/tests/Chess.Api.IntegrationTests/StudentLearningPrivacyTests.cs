using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Chess.Contracts.V1;
using Chess.Domain.Academy;
using Chess.Domain.Identity;
using Chess.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Chess.Api.IntegrationTests;

public sealed class StudentLearningPrivacyTests
{
    [Fact]
    public async Task StudentReceivesJitsiUrlWhileTheClassroomSessionIsOpenRegardlessOfVisualTransmissionState()
    {
        using var factory = new PublicApiFactory(); using var client = factory.CreateClient();
        var now = DateTimeOffset.UtcNow; var owner = UserAccount.Create($"jitsi-owner-{Guid.NewGuid():N}@local.test", "Owner", now); var teacher = UserAccount.Create($"jitsi-teacher-{Guid.NewGuid():N}@local.test", "Teacher", now); teacher.AddRole(SystemRole.Teacher, now); var student = UserAccount.Create($"jitsi-student-{Guid.NewGuid():N}@local.test", "Student", now);
        const string configuredJitsiDomain = "jitsi2.lexonlms.com";
        var academy = Academy.Create($"JITSI-{Guid.NewGuid():N}", "Academia Jitsi", null, owner.Id, null, null, null, null, null, now); var course = AcademyCourse.Create(academy.Id, $"JITSI-C-{Guid.NewGuid():N}", "Curso Jitsi", null, now); var offering = CourseOffering.Create(academy.Id, course.Id, teacher.Id, "Oferta Jitsi", null, now, now.AddDays(30), 0m, 3, 0, null); var enrollment = Enrollment.Create(academy.Id, offering.Id, student.Id, 0m, 3, now); var session = ClassroomSession.Create(academy.Id, offering.Id, teacher.Id, now, now.AddHours(1), configuredJitsiDomain);
        using (var scope = factory.Services.CreateScope()) { var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>(); db.Users.AddRange(owner, teacher, student); db.Academies.Add(academy); db.AcademyCourses.Add(course); db.CourseOfferings.Add(offering); db.Enrollments.Add(enrollment); db.ClassroomSessions.Add(session); await db.SaveChangesAsync(); }
        async Task<StudentEnrollmentDto[]> MineAsync() { using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/learning/mine"); request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token(student.Id, SystemRole.Player)); var response = await client.SendAsync(request); response.EnsureSuccessStatusCode(); return (await response.Content.ReadFromJsonAsync<StudentEnrollmentDto[]>())!; }
        Assert.Equal(string.Empty, Assert.Single(Assert.Single(await MineAsync()).Sessions).MeetingUrl);
        using (var scope = factory.Services.CreateScope()) { var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>(); (await db.ClassroomSessions.SingleAsync(item => item.Id == session.Id)).Open(); await db.SaveChangesAsync(); }
        Assert.StartsWith($"https://{configuredJitsiDomain}/", Assert.Single(Assert.Single(await MineAsync()).Sessions).MeetingUrl);

        using (var start = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/transmission/start"))
        {
            start.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token(teacher.Id, SystemRole.Teacher));
            var response = await client.SendAsync(start);
            response.EnsureSuccessStatusCode();
            Assert.True((await response.Content.ReadFromJsonAsync<TeacherClassroomSessionDto>())!.TransmissionActive);
        }
        using (var replay = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/transmission/start"))
        {
            replay.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token(teacher.Id, SystemRole.Teacher));
            var response = await client.SendAsync(replay);
            response.EnsureSuccessStatusCode();
            Assert.True((await response.Content.ReadFromJsonAsync<TeacherClassroomSessionDto>())!.TransmissionActive);
        }
        var lateEntryProjection = Assert.Single(Assert.Single(await MineAsync()).Sessions);
        Assert.True(lateEntryProjection.TransmissionActive);
        Assert.StartsWith($"https://{configuredJitsiDomain}/", lateEntryProjection.MeetingUrl);

        using (var end = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/teaching/sessions/{session.Id}/transmission/end"))
        {
            end.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token(teacher.Id, SystemRole.Teacher));
            var response = await client.SendAsync(end);
            response.EnsureSuccessStatusCode();
            Assert.False((await response.Content.ReadFromJsonAsync<TeacherClassroomSessionDto>())!.TransmissionActive);
        }
        var endedProjection = Assert.Single(Assert.Single(await MineAsync()).Sessions);
        Assert.False(endedProjection.TransmissionActive);
        Assert.StartsWith($"https://{configuredJitsiDomain}/", endedProjection.MeetingUrl);
    }
    private static string Token(Guid id, SystemRole role) { var claims = new[] { new Claim(JwtRegisteredClaimNames.Sub, id.ToString()), new Claim("session_version", "0"), new Claim(ClaimTypes.Role, role.ToString()) }; var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("integration-test-signing-key-with-at-least-32-bytes")); return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken("ChessModern", "ChessModern.Web", claims, expires: DateTime.UtcNow.AddMinutes(5), signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256))); }
}
