using ConsoleMrV;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

// TODO
// * list move tree, show branches
// * clean navigation across move tree
// * evaluate state for player
//  - how many points do I have? {count * 100}
//  - how many of each resource token do I have? {count * 1}
//  - how many of each resource card do I have? {count * 2}
//  - how many resource cards can I buy? {count * 0.5}
//  - how many resource cards can my opponent(s) buy {count * -0.25}
//  - how close am I to getting a noble {(percentageProgress^2) * 300}
// * sort moves by value adjustment after the move is done

public class Resource {
	public char Code;
	public string Name;
	public string Color;
	public SplendorGame Game;
	public ConsoleColor ConsoleColor;
	public bool IsCommodity, IsConsumable;
	public Resource(SplendorGame game, char code, string name, string color, ConsoleColor consoleColor, bool isCommodity, bool isConsumable) {
		Game = game; Code = code; Name = name; Color = color; ConsoleColor = consoleColor; IsCommodity = isCommodity; IsConsumable = isConsumable;
	}
}

public class Noble {
	public string Name;
	public Price[] Cost;
	public Price[] Value;
	public Noble(string name, string costStr, string valueStr, SplendorGame game) {
		Name = name;
		Cost = Price.ParsePrices(costStr, game);
		Value = Price.ParsePrices(valueStr, game);
	}
	public override string ToString() {
		string costStr = string.Join(", ", Cost);
		string valueStr = string.Join(", ", Value);
		return $"({costStr}; {valueStr})";
	}
}

public struct Price {
	public Resource Resource;
	public float Amount;
	public Price(Resource resource, float amount) { Resource = resource; Amount = amount; }
	public static Price[] ParsePrices(string priceStr, SplendorGame game) {
		var prices = new List<Price>();
		var parts = priceStr.Split(',');
		foreach (var part in parts) {
			var trimmed = part.Trim();
			if (trimmed.Length < 2) continue;
			var amount = int.Parse(trimmed.Substring(0, trimmed.Length - 1));
			var code = trimmed[trimmed.Length - 1];
			prices.Add(new Price(game.GetResourceByCode(code), amount));
		}
		return prices.ToArray();
	}
	public Price Clone() =>new Price(Resource, Amount);
	public override string ToString() => $"{Log.FG(Resource.ConsoleColor)}{Amount}{Resource.Code}{Log.Unhighlight}";
}

public class Player {
	public string Name;
	public PlayerState currentState;
}

public class SplendorGame {
	public SplendorGameState CurrentGameState;
	public List<Player> Players;
	public Noble[] PossibleNobles;
	public Card[][] PossibleCardsByTier;
	public List<PlayerChoice> CurrentChoices = new List<PlayerChoice>();
	public Random Random = new Random(0);

	public void InitializeGame(int numPlayers) {
		Players = new List<Player>();
		for (int i = 0; i < numPlayers; i++) {
			Players.Add(new Player() { Name = $"Player{i}" });
		}
		CurrentGameState = new SplendorGameState(Players, this);
	}

	public Resource[] SplendorResources;
	public SplendorGame() {
		SplendorResources = new Resource[] {
			new Resource(this, 'W', "Diamond", "White", ConsoleColor.White, true, true),
			new Resource(this, 'B', "Sapphire", "Blue", ConsoleColor.Blue, true, true),
			new Resource(this, 'G', "Emerald", "Green", ConsoleColor.Green, true, true),
			new Resource(this, 'R', "Ruby", "Red", ConsoleColor.Red, true, true),
			new Resource(this, 'O', "Onyx", "Black", ConsoleColor.DarkGray, true, true),
			new Resource(this, 'Y', "Gold", "Yellow", ConsoleColor.Yellow, false, true),
			new Resource(this, 'P', "Point", "Black", ConsoleColor.Magenta, false, false),
		};
		string cardData = @"
0;Diamond Mine 0;4G;1W, 1P
0;Diamond Mine 1;3B;1W
0;Diamond Mine 2;2R, 1O;1W
0;Diamond Mine 3;2B, 2O;1W
0;Diamond Mine 4;3W, 1B, 1O;1W
0;Diamond Mine 5;2B, 2G, 1O;1W
0;Diamond Mine 6;1B, 1G, 1R, 1O;1W
0;Diamond Mine 7;1B, 2G, 1R, 1O;1W

0;Sapphire Mine 0;4R;1B, 1P
0;Sapphire Mine 1;3O;1B
0;Sapphire Mine 2;1W, 2O;1B
0;Sapphire Mine 3;2G, 2O;1B
0;Sapphire Mine 4;1B, 3G, 1R;1B
0;Sapphire Mine 5;1W, 2G, 2R;1B
0;Sapphire Mine 6;1W, 1G, 1R, 1O;1B
0;Sapphire Mine 7;1W, 1G, 2R, 1O;1B

0;Emerald Mine 0;4O;1G, 1P
0;Emerald Mine 1;3R;1G
0;Emerald Mine 2;2W, 1B;1G
0;Emerald Mine 3;2B, 2R;1G
0;Emerald Mine 4;1W, 3B, 1G;1G
0;Emerald Mine 5;1B, 2R, 2O;1G
0;Emerald Mine 6;1W, 1B, 1R, 1O;1G
0;Emerald Mine 7;1W, 1B, 1R, 2O;1G

0;Ruby Mine 0;4W;1R, 1P
0;Ruby Mine 1;3W;1R
0;Ruby Mine 2;2B, 1G;1R
0;Ruby Mine 3;2W, 2R;1R
0;Ruby Mine 4;1W, 1R, 3O;1R
0;Ruby Mine 5;2W, 1G, 1O;1R
0;Ruby Mine 6;1W, 1B, 1G, 1O;1R
0;Ruby Mine 7;2W, 1B, 1G, 1O;1R

0;Onyx Mine 0;4B;1O, 1P
0;Onyx Mine 1;3G;1O
0;Onyx Mine 2;2G, 1R;1O
0;Onyx Mine 3;2W, 2G;1O
0;Onyx Mine 4;1G, 3R, 1O;1O
0;Onyx Mine 5;2W, 2B, 1R;1O
0;Onyx Mine 6;1W, 1B, 1G, 1R;1O
0;Onyx Mine 7;1W, 2B, 1G, 1R;1O

1;Diamond Trader 0;2W, 3B, 3R;1W, 1P
1;Diamond Trader 1;3G, 2R, 2O;1W, 1P
1;Diamond Trader 2;1G, 4R, 2O;1W, 2P
1;Diamond Craftsman 0;5R, 3O;1W, 2P
1;Diamond Craftsman 1;5R;1W, 2P
1;Diamond Craftsman 2;6W;1W, 3P

1;Sapphire Trader 0;2B, 3G, 2O;1B, 1P
1;Sapphire Trader 1;2B, 2G, 3R;1B, 1P
1;Sapphire Craftsman 0;2W, 1R, 4O;1B, 2P
1;Sapphire Trader 2;5W, 3B;1B, 2P
1;Sapphire Craftsman 1;5B;1B, 2P
1;Sapphire Craftsman 2;6B;1B, 3P

1;Emerald Craftsman 0;2W, 3B, 2O;1G, 1P
1;Emerald Craftsman 1;3W, 2G, 3R;1G, 1P
1;Emerald Craftsman 2;4W, 2B, 1O;1G, 2P
1;Emerald Trader 0;5B, 3G;1G, 2P
1;Emerald Trader 1;5G;1G, 2P
1;Emerald Trader 2;6G;1G, 3P

1;Ruby Trader 0;2B, 3R, 3O;1R, 1P
1;Ruby Trader 1;2W, 2R, 3O;1R, 1P
1;Ruby Trader 2;1W, 4B, 2G;1R, 2P
1;Ruby Craftsman 0;3W, 5O;1R, 2P
1;Ruby Craftsman 1;5O;1R, 2P
1;Ruby Craftsman 2;6R;1R, 3P

1;Onyx Trader 0;3W, 3G, 2O;1O, 1P
1;Onyx Trader 1;3W, 2B, 3G;1O, 1P
1;Onyx Trader 2;1B, 4G, 2R;1O, 2P
1;Onyx Craftsman 0;5G, 3R;1O, 2P
1;Onyx Craftsman 1;5W;1O, 2P
1;Onyx Craftsman 2;6O;1O, 3P

2;Diamond Castle 0;3B, 3G, 5R, 3O;1W, 3P
2;Diamond Merchants 0;3W, 2R, 6O;1W, 4P
2;Diamond Merchants 1;7O;1W, 4P
2;Diamond Castle 1;3W, 7O;1W, 5P

2;Sapphire Castle 0;3W, 3G, 3R, 5O;1B, 3P
2;Sapphire Merchants 0;6W, 3B, 3O;1B, 4P
2;Sapphire Castle 1;7W;1B, 4P
2;Sapphire Merchants 1;7W, 3B;1B, 5P

2;Emerald Keep 0;5W, 3B, 3R, 3O;1G, 3P
2;Emerald Merchants 0;3W, 6B, 3G;1G, 4P
2;Emerald Castle 1;7B;1G, 4P
2;Emerald Merchants 1;7B, 3G;1G, 5P

2;Ruby Royalty 0;3W, 5B, 3G, 3O;1R, 3P
2;Ruby Merchants 0;3B, 6G, 3R;1R, 4P
2;Ruby Royalty 1;7G;1R, 4P
2;Ruby Merchants 1;7G, 3R;1R, 5P

2;Onyx Shops 0;3W, 3B, 5G, 3R;1O, 3P
2;Onyx Merchants 0;3G, 6R, 3O;1O, 4P
2;Onyx Merchants 1;7R;1O, 4P
2;Onyx Shops 1;7R, 3O;1O, 5P
";
		var cardLines = cardData.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
		var tieredCards = new List<List<Card>>() { new List<Card>(), new List<Card>(), new List<Card>() };
		foreach (var line in cardLines) {
			var parts = line.Split(';');
			if (parts.Length != 4) {
				throw new Exception("Invalid card data line: " + line);
			}
			int tier = int.Parse(parts[0]);
			string name = parts[1];
			string costStr = parts[2];
			string valueStr = parts[3];
			var card = new Card(tier, name, costStr, valueStr, this);
			tieredCards[tier].Add(card);
		}
		PossibleCardsByTier = new Card[3][];
		for (int i = 0; i < 3; i++) { PossibleCardsByTier[i] = tieredCards[i].ToArray(); }

		string nobleData = @"
Anne of Brittany, Queen of France; 3G, 3B, 3W; 3P
Catherine de Medici; 3G, 3B, 3R; 3P
Charles V, Holy Roman Emperor; 3O, 3R, 3W; 3P
Elisabeth of Austria, Queen of France; 3O, 2B, 3W; 3P
Francis I, King of France; 3O, 3R, 3G; 3P
Henry VIII, King of England; 4O, 4R; 3P
Isabella I, Queen of Castile; 4O, 4W; 3P
Mary, Queen of Scots; 4R, 4G; 3P
Niccolo Machiavelli; 4B, 4W; 3P
Suleiman the Magnificent; 4B, 4G; 3P
";
		var nobleLines = nobleData.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
		PossibleNobles = new Noble[nobleLines.Length];
		for (int i = 0; i < nobleLines.Length; i++) {
			var line = nobleLines[i];
			var parts = line.Split(';');
			if (parts.Length != 3) {
				throw new Exception("Invalid noble data line: " + line);
			}
			string name = parts[0].Trim();
			string costStr = parts[1].Trim();
			string valueStr = parts[2].Trim();
			var noble = new Noble(name, costStr, valueStr, this);
			PossibleNobles[i] = noble;
		}
	}
	public Price[] GenerateListOfResources(float countForEach, bool consumableOnly)
	{
		return SplendorResources.Where(r => !consumableOnly || r.IsConsumable)
			.Select(r => new Price(r, countForEach)).ToArray();
	}
	public Card[] ShuffledDeck(Card[] cards) {
		return cards.OrderBy(x => Random.Next()).ToArray();
	}
	public Resource GetResourceByCode(char code) {
		foreach (var res in SplendorResources) { if (res.Code == code) return res; }
		return null;
	}
	public void PrintCurrentState() {
		Console.WriteLine("--------------------------");
		CurrentGameState.PrintState();
		CurrentChoices.Clear();
		CurrentGameState.AppendValidChoicesForCurrentPlayer(CurrentChoices);
		Console.WriteLine("\nValid Choices:");
		for (int i = 0; i < CurrentChoices.Count; i++) {
			Console.Write($"[{i}]: {CurrentChoices[i]}   ");
			if (i > 0 && i % 4 == 0) { Console.WriteLine(); }
		}
		Console.WriteLine();
	}
	public void UpdateFromConsoleInput() {
		Console.WriteLine("\nEnter your choice (or 'exit' to quit): ");
		string input = Console.ReadLine();
		if (input.ToLower() == "exit") {
			Environment.Exit(0);
		}
		if (int.TryParse(input, out int choiceInt) && choiceInt < CurrentChoices.Count) {
			input = CurrentChoices[choiceInt].Text;
		}
		try {
			bool valid = PlayerChoice.DoChoice(input, this, CurrentGameState, true);
			if (!valid) {
				Console.WriteLine($"Did not create new state from \"{input}\".");
			} else {
				PlayerChoice choice = new PlayerChoice(input);
				CurrentGameState = CurrentGameState.CreateNextStateAsClone(choice);
				choice.DoActivateTrigger(this, CurrentGameState, false);
				CurrentGameState.IncrementPlayerIndex();
			}
		} catch (Exception ex) {
			Console.WriteLine("Error processing choice: " + ex);
		}
	}
}

public class PlayerChoice {
	public string Text;
	public PlayerChoice(string description) { Text = description; }
	public bool DoActivateTrigger(SplendorGame game, SplendorGameState state, bool validateOnly) => DoChoice(Text, game, state, validateOnly);
	public static bool DoChoice(string choiceStr, SplendorGame game, SplendorGameState state, bool validateOnly) {
		string[] userParts = choiceStr.Split(':');
		if (userParts.Length < 2) {
			throw new Exception($"user index expected before colon as first argument. failed on: {choiceStr}");
		}
		if (!int.TryParse(userParts[0].Trim(), out int userIndex)) {
			throw new Exception($"user index ({userParts[0]}) fail: {choiceStr}");
		}
		if (state.CurrentPlayerIndex != userIndex) {
			throw new Exception("turn order not in agreement");
		}
		if (userIndex < 0 || userIndex >= game.Players.Count) {
			if (validateOnly) return false;
			throw new Exception("Invalid player index in choice string: " + choiceStr);
		}
		string options = userParts.Length > 1 ? userParts[1].Trim() : "";
		string[] parts = options.Split(' ');
		string choice = parts[0];

		foreach (var action in PlayerCommand.SplendorCommands) {
			if (action.Name != choice) continue;
			if (parts.Length - 1 != action.Parameters.Length) {
				if (validateOnly) return false;
				throw new Exception("Invalid number of parameters for action " + choice);
			}
			string[] arguments = parts.Skip(1).ToArray();
			return action.Command.Invoke(game, state, arguments, validateOnly);
		}
		if (validateOnly) return false;
		throw new Exception("Invalid action name in choice string: " + choiceStr);
	}
	public override string ToString() => Text;
}

public class PlayerCommand {
	public string Name;
	public string[] Parameters;
	public CommandDelegate Command;
	public AppendValidCommandsDelegate AppendCommands;
	public delegate bool CommandDelegate(SplendorGame game, SplendorGameState currentState, string[] arguments, bool validateOnly);
	public delegate void AppendValidCommandsDelegate(SplendorGame game, SplendorGameState currentState, List<PlayerChoice> choices);
	public PlayerCommand(string name, string[] parameters, CommandDelegate action, AppendValidCommandsDelegate validChoices) {
		Name = name;
		Parameters = parameters;
		Command = action;
		AppendCommands = validChoices;
	}
	public static PlayerCommand[] SplendorCommands = new PlayerCommand[]
	{
		new PlayerCommand("take3", new string[] { "choice 1", "choice 2", "choice 3" }, (game, currentState, arguments, validateOnly) =>
		{
			int playerIndex = currentState.CurrentPlayerIndex;
			var playerState = currentState.players[playerIndex];
			char[] resCodes = new char[] { arguments[0][0], arguments[1][0], arguments[2][0] };
			// make sure all choices are different
			if (resCodes[0] == resCodes[1] || resCodes[0] == resCodes[2] || resCodes[1] == resCodes[2])
			{
				if (validateOnly) return false;
				throw new Exception("When taking 3 resources, all must be different types.");
			}
			// check availability
			foreach (var resCode in resCodes)
			{
				Resource res = game.GetResourceByCode(resCode);
				var availableRes = currentState.GetAvailableResourceAmount(res);
				if (availableRes <= 0)
				{
					if (validateOnly) return false;
					throw new Exception("Not enough resources of type " + resCode + " to take.");
				}
			}
			if (validateOnly) return true;
			// take resources
			foreach (var resCode in resCodes)
			{
				Resource res = game.GetResourceByCode(resCode);
				currentState.AddAvailableResourceAmount(res, -1);
				playerState.AddResourceByCode(resCode, 1);
			}
			return true;
		}, (game, currentState, choices) => {
			int playerIndex = currentState.CurrentPlayerIndex;
			var playerState = currentState.players[playerIndex];
			var availableResCodes = currentState.AvailableCommodities;
			// generate all combinations of 3 different resources
			for (int i = 0; i < availableResCodes.Length; i++)
			{
				for (int j = i + 1; j < availableResCodes.Length; j++)
				{
					for (int k = j + 1; k < availableResCodes.Length; k++)
					{
						char res1 = availableResCodes[i].Resource.Code;
						char res2 = availableResCodes[j].Resource.Code;
						char res3 = availableResCodes[k].Resource.Code;
						string choiceStr = $"{playerIndex}: take3 {res1} {res2} {res3}";
						choices.Add(new PlayerChoice(choiceStr));
					}
				}
			}
		}),
		new PlayerCommand("take2", new string[] { "choice" }, (game, currentState, arguments, validateOnly) =>
		{
			int playerIndex = currentState.CurrentPlayerIndex;
			var playerState = currentState.players[playerIndex];
			char resCode = arguments[0][0];
			var availableRes = currentState.AvailableCommodities.First(r => r.Resource.Code == resCode);
			if (availableRes.Amount < 4)
			{
				if (validateOnly) return false;
				throw new Exception("Not enough resources of type " + resCode + " to take 2.");
			}
			if (validateOnly) return true;
			availableRes.Amount -= 2;
			playerState.AddResourceByCode(resCode, 2);
			return true;
		}, (game, currentState, choices) => {
			int playerIndex = currentState.CurrentPlayerIndex;
			var playerState = currentState.players[playerIndex];
			var availableRes = currentState.AvailableCommodities;
			foreach (var res in availableRes)
			{
				if (res.Amount < 4)
				{
					continue;
				}
				string choiceStr = $"{playerIndex}: take2 {res.Resource.Code}";
				choices.Add(new PlayerChoice(choiceStr));
			}
		}),
		new PlayerCommand("reserve", new string[] { "tier", "card index" }, (game, currentState, arguments, validateOnly) =>
		{
				int playerIndex = currentState.CurrentPlayerIndex;
				var playerState = currentState.players[playerIndex];
				int tier = int.Parse(arguments[0]);
				int cardIndex = int.Parse(arguments[1]);
				var card = currentState.RemoveCardFromTier(tier, cardIndex);
				playerState.ReserveCard(card);
				// give gold token if available
				Resource goldType = game.GetResourceByCode('Y');
				float goldResAmount = currentState.GetAvailableResourceAmount(goldType);
				if (goldResAmount > 0)
				{
					if (validateOnly) return true;
					currentState.AddAvailableResourceAmount(goldType, -1);
					playerState.AddResourceByCode('Y', 1);
				}
				return true;
		}, (game, currentState, choices) => {
			int playerIndex = currentState.CurrentPlayerIndex;
			var playerState = currentState.players[playerIndex];
			for (int tier = 0; tier < currentState.GetTierCount(); tier++)
			{
				int availableCardsCount = Math.Min(4, currentState.GetCardCountInTier(tier));
				for (int cardIndex = 0; cardIndex < availableCardsCount; cardIndex++)
				{
					string choiceStr = $"{playerIndex}: reserve {tier} {cardIndex}";
					choices.Add(new PlayerChoice(choiceStr));
				}
			}
		}),
		new PlayerCommand("purchase", new string[] { "tier", "card index" }, (game, currentState, arguments, validateOnly) =>
		{
			int playerIndex = currentState.CurrentPlayerIndex;
			var playerState = currentState.players[playerIndex];
			int tier = int.Parse(arguments[0]);
			int cardIndex = int.Parse(arguments[1]);
			var card = validateOnly ? currentState.GetCardByTier(tier, cardIndex) : currentState.RemoveCardFromTier(tier, cardIndex);
			return currentState.PlayerPurchaseCard(playerState, card, validateOnly);
		}, (game, currentState, choices) => {
			int playerIndex = currentState.CurrentPlayerIndex;
			var playerState = currentState.players[playerIndex];
			for (int tier = 0; tier < currentState.GetTierCount(); tier++)
			{
				int availableCardsCount = Math.Min(4, currentState.GetCardCountInTier(tier));
				for (int cardIndex = 0; cardIndex < availableCardsCount; cardIndex++)
				{
					if (currentState.PlayerPurchaseCard(playerState, currentState.GetCardByTier(tier, cardIndex), true))
					{
						string choiceStr = $"{playerIndex}: purchase {tier} {cardIndex}";
						choices.Add(new PlayerChoice(choiceStr));
					}
				}
			}
		}),
		new PlayerCommand("purchaseReserved", new string[] { "card index" }, (game, currentState, arguments, validateOnly) =>
		{
			int playerIndex = currentState.CurrentPlayerIndex;
			var playerState = currentState.players[playerIndex];
			int cardIndex = int.Parse(arguments[0]);
			if (cardIndex < 0 || cardIndex >= playerState.ReservedCards.Length)
			{
				if (validateOnly) return false;
				throw new Exception("Invalid reserved card index: " + cardIndex);
			}
			var card = playerState.ReservedCards[cardIndex];
			// remove from reserved
			if (!validateOnly)
			{
				var reservedList = playerState.ReservedCards.ToList();
				reservedList.RemoveAt(cardIndex);
				playerState.ReservedCards = reservedList.ToArray();
			}
			return currentState.PlayerPurchaseCard(playerState, card, validateOnly);
		}, (game, currentState, choices) => {
			int playerIndex = currentState.CurrentPlayerIndex;
			var playerState = currentState.players[playerIndex];
			if (playerState.ReservedCards == null || playerState.ReservedCards.Length == 0) {
				return;
			}
			for (int cardIndex = 0; cardIndex < playerState.ReservedCards.Length; cardIndex++)
			{
				if (currentState.PlayerPurchaseCard(playerState, playerState.ReservedCards[cardIndex], true))
				{
					string choiceStr = $"purchaseReserved {cardIndex}";
					choices.Add(new PlayerChoice(choiceStr));
				}
			}
		}),
		new PlayerCommand("next", new string[] {"index"}, (game, currentState, arguments, validateOnly) => {
			int playerIndex = currentState.CurrentPlayerIndex;
			var playerState = currentState.players[playerIndex];
			int.TryParse(arguments[0], out int indexArgument);
			int index = 0;
			foreach(var key in currentState.nextState.Keys)
			{
				if (index == indexArgument)
				{
					if (validateOnly) return true;
					game.CurrentGameState = currentState.nextState[key];
					return false;
				}
				++index;
			}
			if (!validateOnly) throw new Exception("Invalid next state index: " + indexArgument);
			return false;
		}, (game, currentState, choices) => {
			int playerIndex = currentState.CurrentPlayerIndex;
			int index = 0;
			foreach(var key in currentState.nextState.Keys)
			{
				string choiceStr = $"{playerIndex}: next {index} // {key}";
				choices.Add(new PlayerChoice(choiceStr));
				++index;
			}
		}),
		new PlayerCommand("prev", new string[] {""}, (game, currentState, arguments, validateOnly) => {
			if (validateOnly) return true;
			game.CurrentGameState = currentState.previousState;
			return false;
		}, (game, currentState, choices) => {
			int playerIndex = currentState.CurrentPlayerIndex;
			if (currentState.previousState != null)
			{
				string choiceStr = $"{playerIndex}: prev";
				choices.Add(new PlayerChoice(choiceStr));
			}
		}),
	};
}

public class SplendorGameState {
	private SplendorGame _game;
	public SplendorGameState previousState;
	public PlayerChoice ChoiceSource;
	public Dictionary<PlayerChoice, SplendorGameState> nextState = new Dictionary<PlayerChoice, SplendorGameState>();
	public int CurrentPlayerIndex;
	private Price[] availableResources;
	private Noble[] availableNobles;
	private Card[][] cardsByTier;
	public PlayerState[] players;
	private bool cardsIdenticalToPreviousState;
	private bool noblesIdenticalToPreviousState;
	public SplendorGameState() { }
	public SplendorGameState(List<Player> playersList, SplendorGame game) {
		_game = game;
		players = new PlayerState[playersList.Count];
		for (int i = 0; i < playersList.Count; i++) {
			players[i] = CreateInitialPlayerState(playersList[i], game);
		}
		CurrentPlayerIndex = 0;
		cardsByTier = new Card[3][];
		for (int tier = 0; tier < 3; tier++) {
			var shuffledDeck = game.ShuffledDeck(game.PossibleCardsByTier[tier]);
			cardsByTier[tier] = shuffledDeck.ToArray();
		}
		cardsIdenticalToPreviousState = false;
		availableResources = game.GenerateListOfResources(5, true);
		availableNobles = game.PossibleNobles.OrderBy(x => game.Random.Next()).Take(playersList.Count + 1).ToArray();
	}
	public Price[] AvailableCommodities => availableResources.Where(r => r.Amount > 0 && r.Resource.IsCommodity).ToArray();
	public float GetAvailableResourceAmount(Resource resource) => GetAvailableResourceAmount(resource.Code);
	public float GetAvailableResourceAmount(char code) {
		for (int i = 0; i < availableResources.Length; i++) {
			if(availableResources[i].Resource.Code == code) {
				return availableResources[i].Amount;
			}
		}
		return 0;
	}
	public void AddAvailableResourceAmount(Resource resource, float amount) => AddAvailableResourceAmount(resource.Code, amount);
	public void AddAvailableResourceAmount(char code, float amount) {
		for (int i = 0; i < availableResources.Length; i++) {
			if (availableResources[i].Resource.Code == code) {
				availableResources[i].Amount += amount;
				return;
			}
		}
	}
	public int GetTierCount() => cardsByTier.Length;
	public int GetCardCountInTier(int tier) => cardsByTier[tier].Length;
	public Card GetCardByTier(int tier, int index) => cardsByTier[tier][index];
	public void PrintState() {
		Console.WriteLine($"[{ChoiceSource}] Current Player: {players[CurrentPlayerIndex].player.Name}");
		Console.Write("Available Resources:");
		foreach (var res in availableResources) {
			Log.Print($" {res}");
		}
		Console.Write("     \nNobles: ");
		foreach (var noble in availableNobles) {
			Log.Print($" {noble}");
		}
		//Console.Write("     \nCards by Tier:");
		for (int tier = cardsByTier.Length-1; tier >= 0; --tier) {
			Console.Write($"       \nTier {tier}: ");
			int count = Math.Min(cardsByTier[tier].Length, 4);
			for (int i = 0; i < count; i++) {
				var card = cardsByTier[tier][i];
				Log.Print($" {card}");
			}
		}
		for (int i = 0; i < players.Length; i++) {
			var playerState = players[i];
			Console.Write($"     \nPlayer: {playerState.player.Name} ({playerState.GetTotalPoints()}pts)");
			Console.Write(" (");
			foreach (var noble in playerState.ownedNobles) {
				Log.Print($" {noble}");
			}
			Log.Print($") Resources: {playerState.GetResourceSummary()}");
			Console.Write("     \nOwned Cards:");
			foreach (var card in playerState.OwnedCards) {
				Log.Print($" {card}");
			}
		}
	}
	public Card RemoveCardFromTier(int tier, int cardIndex) {
		if (cardsIdenticalToPreviousState) {
			var clonedCardsByTier = new Card[cardsByTier.Length][];
			for (int i = 0; i < cardsByTier.Length; i++) {
				clonedCardsByTier[i] = cardsByTier[i].ToArray();
			}
			cardsByTier = clonedCardsByTier;
			cardsIdenticalToPreviousState = false;
		}
		Card removedCard = cardsByTier[tier][cardIndex];
		var tierCards = cardsByTier[tier].ToList();
		tierCards.RemoveAt(cardIndex);
		cardsByTier[tier] = tierCards.ToArray();
		return removedCard;
	}
	public Noble RemoveNoble(int nobleIndex) {
		if (noblesIdenticalToPreviousState) {
			availableNobles = availableNobles.ToArray();
			noblesIdenticalToPreviousState = false;
		}
		Noble removedNoble = availableNobles[nobleIndex];
		var noblesList = availableNobles.ToList();
		noblesList.RemoveAt(nobleIndex);
		availableNobles = noblesList.ToArray();
		return removedNoble;
	}
	public SplendorGameState CreateNextStateAsClone(PlayerChoice choice) {
		var cloned = new SplendorGameState {
			ChoiceSource = choice,
			previousState = this,
			CurrentPlayerIndex = CurrentPlayerIndex,
			players = new PlayerState[players.Length],
			availableNobles = availableNobles,
			noblesIdenticalToPreviousState = true,
			cardsByTier = cardsByTier,
			cardsIdenticalToPreviousState = true,
		};
		for (int i = 0; i < players.Length; i++) {
			cloned.players[i] = players[i].Clone();
		}
		cloned.availableResources = new Price[availableResources.Length];
		for (int i = 0; i < availableResources.Length; i++) {
			cloned.availableResources[i] = availableResources[i];
		}
		nextState[choice] = cloned;
		return cloned;
	}
	public int IncrementPlayerIndex() {
		return CurrentPlayerIndex = (CurrentPlayerIndex + 1) % players.Length;
	}
	private PlayerState CreateInitialPlayerState(Player player, SplendorGame game) {
		return new PlayerState() {
			player = player,
			Resources = game.GenerateListOfResources(0, true),
			OwnedCards = new Card[] { },
			ownedNobles = new Noble[] { }
		};
	}

	public bool PlayerPurchaseCard(PlayerState playerState, Card card, bool validateOnly) {
		// check if player can afford the card
		foreach (var cost in card.Cost) {
			float playerAmountTotal = playerState.GetResourceAmount(cost.Resource);
			if (playerAmountTotal < cost.Amount) {
				if (validateOnly) return false;
				throw new Exception($"{playerState.player.Name} cannot afford the card: {card} with {string.Join(", ", playerState.GetResourceAmounts())}");
			}
			float cardAmount = playerState.GetResourceCardAmount(cost.Resource);
			if (cardAmount >= cost.Amount) continue; // cards cover the cost
			float remainingCost = cost.Amount - cardAmount;
			float playersResourceTokens = playerState.GetResourceTokenAmount(cost.Resource);
			float goldToken = playerState.GetResourceTokenAmountByCode('Y');
			float totalAvailable = playersResourceTokens + goldToken;
			if (totalAvailable < remainingCost) {
				if (validateOnly) return false;
				throw new Exception($"{playerState.player.Name} cannot afford the card: {card}, even with gold tokens, with {string.Join(", ", playerState.GetResourceAmounts())}");
			}
			if (!validateOnly) {
				if (playersResourceTokens >= remainingCost) {
					playersResourceTokens -= remainingCost;
					AddAvailableResourceAmount(cost.Resource, remainingCost);
				} else {
					float goldNeeded = remainingCost - playersResourceTokens;
					playersResourceTokens = 0;
					playerState.AddResourceByCode('Y', -goldNeeded);
					AddAvailableResourceAmount('Y', remainingCost);
				}
				playerState.SetResourceByCode(cost.Resource.Code, playersResourceTokens);
			}
		}
		if (validateOnly) return true;
		// add card to player's owned cards
		var ownedCardsList = playerState.OwnedCards.ToList();
		ownedCardsList.Add(card);
		playerState.OwnedCards = ownedCardsList.ToArray();
		// check for nobles
		List<Noble> affordableNobles = new List<Noble>();
		for (int i = 0; i < availableNobles.Length; i++) {
			var noble = availableNobles[i];
			bool canAffordNoble = playerState.PlayerHasSufficientResourceCards(noble.Cost);
			if (canAffordNoble) {
				affordableNobles.Add(noble);
			}
		}
		if (!validateOnly && affordableNobles.Count > 0) {
			// for simplicity, automatically take the first affordable noble. TODO implement some interrupt that lets the user decide?
			var nobleToTake = affordableNobles[0];
			var nobleIndex = Array.IndexOf(availableNobles, nobleToTake);
			var takenNoble = RemoveNoble(nobleIndex);
			playerState.AddNoble(takenNoble);
		}
		return true;
	}
	public void AppendValidChoicesForCurrentPlayer(List<PlayerChoice> choices) {
		int playerIndex = CurrentPlayerIndex;
		var playerState = players[playerIndex];
		foreach (var action in PlayerCommand.SplendorCommands) {
			action.AppendCommands?.Invoke(null, this, choices);
		}
	}
}

public class PlayerState {
	public Player player;
	public Price[] Resources;
	public Card[] OwnedCards;
	public Card[] ReservedCards;
	public Noble[] ownedNobles;
	public string GetResourceSummary() {
		StringBuilder sb = new StringBuilder();
		for(int i = 0; i < Resources.Length; ++i) {
			float tokenAmount = Resources[i].Amount;
			float cardAmount = GetResourceCardAmount(Resources[i].Resource);
			ConsoleColor cc = Resources[i].Resource.ConsoleColor;
			sb.Append($" {Log.FG(cc)}{cardAmount+tokenAmount}{Resources[i].Resource.Code} [{cardAmount}]+{tokenAmount}{Log.Unhighlight}");
		}
		return sb.ToString();
	}
	public float SumCardResources(char code) {
		float total = 0;
		foreach (var card in OwnedCards) {
			total += card.GetValueAmount(code);
		}
		return total;
	}
	public float GetResourceByCode(char code) {
		foreach (var res in Resources) { if (res.Resource.Code == code) { return res.Amount; } }
		return 0;
	}
	public void SetResourceByCode(char code, float amount) {
		for (var i = 0; i < Resources.Length; i++) {
			if (Resources[i].Resource.Code == code) {
				Resources[i].Amount = amount;
				return;
			}
		}
	}
	public void AddNoble(Noble noble) {
		var nobleList = ownedNobles?.ToList() ?? new List<Noble>();
		nobleList.Add(noble);
		ownedNobles = nobleList.ToArray();
	}
	public void AddResourceByCode(char code, float amount) {
		for (var i = 0; i < Resources.Length; i++) {
			if (Resources[i].Resource.Code == code) {
				Resources[i].Amount += amount;
				return;
			}
		}
	}
	public float GetTotalPoints() {
		float total = 0;
		foreach (var card in OwnedCards) {
			total += card.GetValueAmount('P');
		}
		foreach (var noble in ownedNobles) {
			total += GetResourceAmount('P', noble.Value);
		}
		return total;
	}
	public Price[] GetResourceAmounts() {
		var resourceAmounts = new List<Price>();
		foreach (var res in Resources) {
			float tokenAmount = res.Amount;
			float cardAmount = GetResourceCardAmount(res.Resource);
			resourceAmounts.Add(new Price(res.Resource, tokenAmount + cardAmount));
		}
		return resourceAmounts.ToArray();
	}
	public float GetResourceAmount(Resource resource) {
		float tokenAmount = GetResourceTokenAmount(resource);
		float cardAmount = GetResourceCardAmount(resource);
		return tokenAmount + cardAmount;
	}
	public float GetResourceTokenAmount(Resource resource) => GetResourceAmount(resource, Resources);
	public float GetResourceTokenAmountByCode(char code) => GetResourceAmountByCode(code, Resources);
	public static float GetResourceAmount(Resource resource, Price[] resources) => GetResourceAmount(resource.Code, resources);
	public static float GetResourceAmount(char code, Price[] resources) {
		foreach (var res in resources) {
			if (res.Resource.Code == code) { return res.Amount; }
		}
		return 0;
	}
	public static float GetResourceAmountByCode(char code, Price[] resources) {
		foreach (var res in resources) {
			if (res.Resource.Code == code) { return res.Amount; }
		}
		return 0;
	}
	public float GetResourceCardAmount(Resource resource) {
		float amount = 0;
		foreach (var card in OwnedCards) { amount += card.GetValueAmount(resource); }
		return amount;
	}
	public bool PlayerHasSufficientResourceCards(Price[] cost) {
		foreach (var price in cost) {
			float cardAmount = GetResourceCardAmount(price.Resource);
			if (cardAmount < price.Amount) { return false; }
		}
		return true;
	}
	public PlayerState Clone() {
		var cloned = new PlayerState {
			player = player,
			Resources = Resources.Select(r => r.Clone()).ToArray(),
			OwnedCards = OwnedCards.ToArray(),
			ownedNobles = ownedNobles
		};
		return cloned;
	}
	public void ReserveCard(Card card) {
		var reservedList = ReservedCards?.ToList() ?? new List<Card>();
		reservedList.Add(card);
		ReservedCards = reservedList.ToArray();
	}
}

public class Card {
	public int Tier;
	public string Name;
	public Price[] Cost;
	public Price[] Value;
	public Resource MainResourceOutput;
	public Card(int tier, string name, string costStr, string valueStr, SplendorGame game) {
		Tier = tier;
		Name = name;
		Cost = Price.ParsePrices(costStr, game);
		Value = Price.ParsePrices(valueStr, game);
		float biggestOutput = 0;
		for (int i = 0; i < Value.Length; i++) {
			Price p = Value[i];
			if (p.Resource.Code != 'P' && (biggestOutput == 0 || p.Amount > biggestOutput)) {
				MainResourceOutput = Value[i].Resource;
				biggestOutput = p.Amount;
			}
		}
	}
	public float GetValueAmount(Resource resource) => GetValueAmount(resource.Code);
	public float GetValueAmount(char code) {
		foreach (var val in Value) { if (val.Resource.Code == code) { return val.Amount; } }
		return 0;
	}
	public override string ToString() {
		string costStr = string.Join(" ", Cost);
		string valueStr = string.Join(" ", Value);
		string Hl(string text) => $"{Log.FG(MainResourceOutput.ConsoleColor)}{text}{Log.Unhighlight}";
		return $"{Hl("(")}{valueStr}{Hl(":")}{costStr}{Hl(")")}";
	}
}

public class Program {
	public static void Main(string[] args) {
		SplendorGame game = new SplendorGame();
		game.InitializeGame(2);
		while (true) {
			game.PrintCurrentState();
			game.UpdateFromConsoleInput();
		}
	}
}
