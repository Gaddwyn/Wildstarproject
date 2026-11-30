using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using NexusForever.Database.Group.Model;

namespace NexusForever.Database.Group.Repository
{
    public class CharacterRepository
    {
        #region Dependency Injection

        private readonly GroupContext _context;

        public CharacterRepository(
            GroupContext context)
        {
            _context = context;
        }

        #endregion

        /// <summary>
        /// Add supplied <see cref="CharacterModel"/> to the local database, returning the persisted model.
        /// </summary>
        /// <remarks>
        /// Character creation fires several player-state messages in quick succession, each independently
        /// resolving the same not-yet-cached character - without an immediate save here, two concurrently
        /// processed messages can both decide the character doesn't exist locally yet and both try to insert
        /// it, so the loser must recover by using the winner's already-committed row instead of throwing.
        /// </remarks>
        public async Task<CharacterModel> AddCharacterAsync(CharacterModel character)
        {
            _context.Character.Add(character);

            try
            {
                await _context.SaveChangesAsync();
                return character;
            }
            catch (DbUpdateException ex) when (ex.InnerException is MySqlException { ErrorCode: MySqlErrorCode.DuplicateKeyEntry })
            {
                _context.Entry(character).State = EntityState.Detached;
                return await GetCharacterAsync(character.CharacterId, character.RealmId);
            }
        }

        public void RemoveCharacter(CharacterModel character)
        {
            _context.Character.Remove(character);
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

        public async Task<CharacterModel> GetNextCharacterWithDirtyStats()
        {
            return await 
                IncludeCharacter(_context.Character)
                .Where(c => c.StatsDirty)
                .FirstOrDefaultAsync();
        }

        public async Task<CharacterModel> GetNextCharacterWithDirtyRealm()
        {
            return await 
                IncludeCharacter(_context.Character)
                .Where(c => c.RealmDirty)
                .FirstOrDefaultAsync();
        }

        private IQueryable<CharacterModel> IncludeCharacter(IQueryable<CharacterModel> query)
        {
            return query
                .AsSingleQuery()
                .Include(c => c.Invite)
                .Include(c => c.Groups)
                .Include(c => c.Stats)
                .Include(c => c.Properties);
        }
    }
}
