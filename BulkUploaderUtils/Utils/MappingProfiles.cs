using AutoMapper;
using Data.Models;
using Microsoft.Extensions.Logging.Abstractions;

namespace BulkUploaderUtils.Utils
{
    public static class ClassMappings
    {
        public static readonly IMapper Mapper;


        /// <summary>
        /// Configures a static instance of a mapper
        /// </summary>
        static ClassMappings()
        {
            MapperConfiguration config = new MapperConfiguration(
                cfg => cfg.AddProfile<MigrationProfiles>(),
                NullLoggerFactory.Instance);
            Mapper = config.CreateMapper();
        }
    }

    /// <summary>
    /// Defines set of Automapper profiles
    /// </summary>
    public class MigrationProfiles : Profile
    {
        public MigrationProfiles()
        {
           // CreateMap<Account, AccountXls>().ReverseMap();

            // Use CreateMap... Etc.. here (Profile methods are the same as configuration methods)
        }
    }
}