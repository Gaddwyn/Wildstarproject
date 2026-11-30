using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using NexusForever.Database.Friendship.Model;

namespace NexusForever.Database.Friendship.Repository
{
    public class CharacterRepository
    {
        private readonly FriendshipContext _context;

        public CharacterRepository(
            FriendshipContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Add supplied <see cref="CharacterModel"/> to the local database, returning the persisted model.
        /// </summary>
        /// <remarks>
        /// Character creation fires several player-state messages in quick succession, each independently
        /// resolving the same not-yet-cached character - without an immediate save here, two concurrently
        /// processed messages can both decide the character doesn't exist locally yet and both try to insert
        /// it, so the loser must recover by using the winner's already-committed row instead of throwing.
        /// </remarks>
        public async Task<CharacterModel> AddCharacterAsync(CharacterModel model)
        {
            _context.Character.Add(model);

            try
            {
                await _context.SaveChangesAsync();
                return model;
            }
            catch (DbUpdateException ex) when (ex.InnerException is MySqlException { ErrorCode: MySqlErrorCode.DuplicateKeyEntry })
            {
                _context.Entry(model).State = EntityState.Detached;
                return await GetCharacterAsync(model.CharacterId, model.RealmId);
            }
        }

        public async Task<CharacterModel> GetCharacterAsync(ulong id, ushort realmId)
        {
            return await IncludeCharacter(_context.Character)
                .SingleOrDefaultAsync(c => c.CharacterId == id && c.RealmId == realmId);
        }

        public async Task<CharacterModel> GetCharacterAsync(string name, string realmName)
        {
            return await IncludeCharacter(_context.Character)
                .SingleOrDefaultAsync(c => c.Name == name && c.RealmName == realmName);
        }

        private static IQueryable<CharacterModel> IncludeCharacter(IQueryable<CharacterModel> query)
        {
            return query
                .Include(c => c.Account)
                .Include(c => c.Friends)
                .Include(c => c.FriendsInverse)
                .Include(c => c.FriendInvites)
                .Include(c => c.FriendInvitesPending)
                .Include(c => c.Stats);
        }
    }
}
