using Microsoft.Extensions.DependencyInjection;
using NexusForever.API.Character.Client;
using NexusForever.Database.Friendship.Model;
using NexusForever.Database.Friendship.Repository;
using NexusForever.Server.Friendship.Game.Account;

namespace NexusForever.Server.Friendship.Game.Character
{
    public class CharacterManager
    {
        // scoped character cache to prevent multiple database calls for the same character during a request
        private readonly Dictionary<Identity, Character> _characterCache = [];
        private readonly Dictionary<IdentityName, Character> _characterNameCache = [];

        #region Dependency Injection

        private readonly CharacterRepository _repository;
        private readonly CharacterAPIClient _apiClient;
        private readonly AccountManager _accountManager;
        private readonly IServiceProvider _serviceProvider;

        public CharacterManager(
            CharacterRepository repository,
            CharacterAPIClient apiClient,
            AccountManager accountManager,
            IServiceProvider serviceProvider)
        {
            _repository      = repository;
            _apiClient       = apiClient;
            _accountManager  = accountManager;
            _serviceProvider = serviceProvider;
        }

        #endregion


        /// <summary>
        /// Get an <see cref="Character"/> with the specified character identity.
        /// </summary>
        /// <remarks>
        /// If the character does not exist in the database it will not be fetched from the API.
        /// A local cache is used to prevent multiple database calls for the same character during a single request.
        /// </remarks>
        /// <param name="identity">Identity of the <see cref="Character"/> to return.</param>
        public async Task<Character> GetCharacterAsync(Identity identity)
        {
            if (_characterCache.TryGetValue(identity, out Character character))
                return character;

            CharacterModel characterModel = await _repository.GetCharacterAsync(identity.Id, identity.RealmId);
            if (characterModel == null)
                return null;

            return InitialiseCharacter(characterModel);
        }

        /// <summary>
        /// Get an <see cref="Character"/> with the specified character identity.
        /// </summary>
        /// <remarks>
        /// If the character does not exist in the database it will be fetched from the API and saved to the local database.
        /// A local cache is used to prevent multiple database calls for the same character during a single request.
        /// </remarks>
        /// <param name="identity">Identity of the <see cref="Character"/> to return.</param>
        public async Task<Character> GetCharacterRemoteAsync(Identity identity)
        {
            if (_characterCache.TryGetValue(identity, out Character character))
                return character;

            CharacterModel databaseModel = await _repository.GetCharacterAsync(identity.Id, identity.RealmId);
            if (databaseModel == null)
            {
                API.Model.Character.Character apiModel = await _apiClient.GetCharacterAsync(identity.ToAPIdentity());
                if (apiModel == null)
                    return null;

                Account.Account account = await _accountManager.GetAccountAsync(apiModel.AccountId);
                if (account == null)
                    return null;

                databaseModel = await _repository.AddCharacterAsync(apiModel.ToDatabaseCharacter());
            }

            return InitialiseCharacter(databaseModel);
        }

        /// <summary>
        /// Get an <see cref="Character"/> with the specified character name identity.
        /// </summary>
        /// <remarks>
        /// If the character does not exist in the database it will be fetched from the API and saved to the local database.
        /// A local cache is used to prevent multiple database calls for the same character during a single request.
        /// </remarks>
        /// <param name="identity">Name identity of the <see cref="Character"/> to return.</param>
        public async Task<Character> GetCharacterRemoteAsync(IdentityName identity)
        {
            if (_characterNameCache.TryGetValue(identity, out Character character))
                return character;

            CharacterModel characterModel = await _repository.GetCharacterAsync(identity.Name, identity.RealmName);
            if (characterModel == null)
            {
                API.Model.Character.Character apiCharacter = await _apiClient.GetCharacterAsync(identity.ToAPIdentityName());
                if (apiCharacter == null)
                    return null;

                Account.Account account = await _accountManager.GetAccountAsync(apiCharacter.AccountId);
                if (account == null)
                    return null;

                characterModel = await _repository.AddCharacterAsync(apiCharacter.ToDatabaseCharacter());
            }

            return InitialiseCharacter(characterModel);
        }

        private Character InitialiseCharacter(CharacterModel model)
        {
            var identity = new Identity
            {
                Id      = model.CharacterId,
                RealmId = model.RealmId
            };

            // the same character can be resolved more than once within a single request (eg. once directly by
            // identity, once again via a friend list or the account's active character) - without checking both
            // caches first, the second resolution builds a redundant Character instance and crashes on the
            // duplicate-key Add below instead of reusing the one already cached, as this class's own contract
            // ("prevent multiple database calls for the same character during a request") promises it should.
            if (_characterCache.TryGetValue(identity, out Character existing))
                return existing;

            var identityName = new IdentityName
            {
                Name      = model.Name,
                RealmName = model.RealmName
            };

            if (_characterNameCache.TryGetValue(identityName, out existing))
                return existing;

            var character = _serviceProvider.GetRequiredService<Character>();
            character.Initialise(model);
            _characterCache.Add(identity, character);
            _characterNameCache.Add(identityName, character);
            return character;
        }
    }
}
