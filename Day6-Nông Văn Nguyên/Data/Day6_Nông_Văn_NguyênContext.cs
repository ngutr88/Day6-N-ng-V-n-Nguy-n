using Day6_Nông_Văn_Nguyên.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

public class Day6_Nông_Văn_NguyênContext(DbContextOptions<Day6_Nông_Văn_NguyênContext> options)
    : IdentityDbContext(options)
{
    public DbSet<Product> Product { get; set; } = default!;
}
