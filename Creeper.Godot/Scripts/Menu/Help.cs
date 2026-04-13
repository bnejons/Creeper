using Godot;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

public partial class Help : Control
{
	private const string MAIN_MENU_SCENE = "res://Scenes/Menu/MainMenu.tscn";
	private const string TUTORIAL_SCENE_1 = "res://Scenes/Menu/Tutorials/TutorialScene1.tscn";
	private const string TUTORIAL_SCENE_2 = "res://Scenes/Menu/Tutorials/TutorialScene2.tscn";
	private const string TUTORIAL_SCENE_3 = "res://Scenes/Menu/Tutorials/TutorialScene3.tscn";

	private Button _prevButton;
	private Button _nextButton;
	private Button _backButton;
	private Button _tutorialsButton;

	private Label _counterLabel;
	private Label _titleLabel;

	private TextureRect _slideImage1;
	private TextureRect _slideImage2;
	private RichTextLabel _slideText;

	public static int StartSlide = 0;

	private int _index = 0;

	private class Slide
	{
		public string Title;
		public string Body;
		public Texture2D Image1;
		public Texture2D Image2;
	}

	private List<Slide> _slides;

	public override void _Ready()
	{
		_prevButton = GetNode<Button>("Center/Panel/Margins/VBox/ContentRow/PrevButton");
		_nextButton = GetNode<Button>("Center/Panel/Margins/VBox/ContentRow/NextButton");
		_backButton = GetNode<Button>("Center/Panel/Margins/VBox/FooterRow/BackButton");
		_tutorialsButton = GetNode<Button>("Center/Panel/Margins/VBox/FooterRow/TutorialButton");

		_counterLabel = GetNode<Label>("Center/Panel/Margins/VBox/HeaderRow/CounterLabel");
		_titleLabel = GetNode<Label>("Center/Panel/Margins/VBox/HeaderRow/TitleLabel");

		_slideImage1 = GetNode<TextureRect>("Center/Panel/Margins/VBox/ContentRow/SlideBox/ImagesRow/SlideImage1");
		_slideImage2 = GetNode<TextureRect>("Center/Panel/Margins/VBox/ContentRow/SlideBox/ImagesRow/SlideImage2");
		_slideText = GetNode<RichTextLabel>("Center/Panel/Margins/VBox/ContentRow/SlideBox/SlideText");

		_prevButton.Pressed += PrevSlide;
		_nextButton.Pressed += NextSlide;
		_backButton.Pressed += () =>
		{
			var gameData = GetNode<GameData>("/root/GameData");
			var returnScene = gameData.ReturnScene ?? MAIN_MENU_SCENE;
			GetTree().ChangeSceneToFile(returnScene);
		};
		_tutorialsButton.Pressed += PlayTutorial;

		_slides = new List<Slide>
		{
			new Slide {
				Title = "Using Pins",
				Body = "Pins can be moved vertically, horizontally or diagonally.\nJumping diagonally over a tile claims it for your own.\n",
				Image1 = GD.Load<Texture2D>("res://Assets/Menus/HelpMenu/help1.png"),
				Image2 = GD.Load<Texture2D>("res://Assets/Menus/HelpMenu/help2.png")
			},
			new Slide {
				Title = "Combating Opponents",
				Body = "Pins can jump opponent tiles and convert them.\nPins can also vertically or horizontally jump opponent pins to remove them.\nCapturing all opponent pins results in a draw.\n",
				Image1 = GD.Load<Texture2D>("res://Assets/Menus/HelpMenu/help3.png"),
				Image2 = GD.Load<Texture2D>("res://Assets/Menus/HelpMenu/help5.png")
			},
			new Slide {
				Title = "Winning",
				Body = "You win when your bases are connected by your tiles.\nTiles must be connected vertically or horizontally, not diagonally.\n",
				Image1 = GD.Load<Texture2D>("res://Assets/Menus/HelpMenu/help7.png"),
				Image2 = null
			},
		};

		ShowSlide(StartSlide);
		StartSlide = 0;
	}

	private void PrevSlide()
	{
		if (_index > 0)
		{
			ShowSlide(_index - 1);
		}
	}

	private void NextSlide()
	{
		if (_index < _slides.Count - 1)
		{
			ShowSlide(_index + 1);
		}
	}

	private void ShowSlide(int newIndex)
	{
		_index = newIndex;

		var slide = _slides[_index];

		_titleLabel.Text = slide.Title;
		_counterLabel.Text = $"{_index + 1} / {_slides.Count}";

		_slideText.Text = slide.Body;

		_slideImage1.Texture = slide.Image1;
		_slideImage2.Texture = slide.Image2;

		bool hasImage1 = slide.Image1 != null;
		bool hasImage2 = slide.Image2 != null;

		_slideImage1.Visible = hasImage1;
		_slideImage2.Visible = hasImage2;


		_prevButton.Disabled = (_index == 0);
		_nextButton.Disabled = (_index == _slides.Count - 1);
	}

	private void PlayTutorial()
	{
		if (_index == 0)
		{
			GetTree().ChangeSceneToFile(TUTORIAL_SCENE_1);
		}
		else if (_index == 1)
		{
			GetTree().ChangeSceneToFile(TUTORIAL_SCENE_2);
		}
		else if (_index == 2)
		{
			GetTree().ChangeSceneToFile(TUTORIAL_SCENE_3);
		}
	}
}
