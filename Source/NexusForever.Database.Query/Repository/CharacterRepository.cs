using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using NexusForever.Database.Query.Model;

namespace NexusForever.Database.Query.Repository
{
    public class CharacterRepository
    {
        #region Dependency Injection

        private readonly QueryContext _context;

        public CharacterRepository(
            QueryContext context)
        {
            _context = context;
        }

        #endregion

        /// <summary>
        /// Add supplied <see cref="CharacterModel"/> to the local database, returning the persisted model.
        /// </summary>
        /// <remarks>
        /// Character creation fires several player-state messages in quick succession (world/zone/stat updates),
        /// each independently resolving the same not-yet-cached character - without an immediate save here, two
        /// concurrently processed messages can both decide the character doesn't exist locally yet and both try
        /// to insert it, so the loser must recover by using the winner's already-committed row instead of throwing.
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

        public async Task<CharacterModel> GetCharacterAsync(ulong characterId, uint realmId)
        {
            return await _context.Character.SingleOrDefaultAsync(c => c.CharacterId == characterId && c.RealmId == realmId);
        }
    }
}
