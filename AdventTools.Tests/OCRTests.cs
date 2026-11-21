using static AdventOfCode.OCR;

namespace AdventOfCode;

public class OCRTests
{
	[Test]
	public async Task CharacterEnumerationWorksOnArrays()
	{
		var inputStr = new string[] {
			" ##  #  # ###  ###  ###   ##  #  # ####",
			"#  # #  # #  # #  # #  # #  # #  #    #",
			"#  # #### #  # #  # #  # #  # #  #   # ",
			"#### #  # ###  ###  ###  #### #  #  #  ",
			"#  # #  # #    # #  #    #  # #  # #   ",
			"#  # #  # #    #  # #    #  #  ##  ####"};

		var inputArr = new char[39, 6];

		for (var i = 0; i < inputStr.Length; i++) {
			for (var j = 0; j < inputStr[i].Length; j++) {
				inputArr[j, i] = inputStr[i][j];
			}
		}

		await Assert.That(FindCharacters(inputArr, 6, inputArr.GetLength(0), GetPixel)).IsEquivalentTo([
			(00, 4),
			(05, 4),
			(10, 4),
			(15, 4),
			(20, 4),
			(25, 4),
			(30, 4),
			(35, 4),
		]);
	}

	[Test]
	public async Task CharacterEnumerationWorksOnStrings()
	{
		var inputStr = new string[] {
			" ##  #  # ###  ###  ###   ##  #  # ####",
			"#  # #  # #  # #  # #  # #  # #  #    #",
			"#  # #### #  # #  # #  # #  # #  #   # ",
			"#### #  # ###  ###  ###  #### #  #  #  ",
			"#  # #  # #    # #  #    #  # #  # #   ",
			"#  # #  # #    #  # #    #  #  ##  ####"};

		await Assert.That(FindCharacters(inputStr, 6, inputStr[0].Length, GetPixel)).IsEquivalentTo([
			(00, 4),
			(05, 4),
			(10, 4),
			(15, 4),
			(20, 4),
			(25, 4),
			(30, 4),
			(35, 4),
		]);
	}

	[Test]
	public async Task HashingWorksCorrectlyWithoutTrailingSpaces()
	{
		var z1 = new[] {
			"####",
			"   #",
			"  #",
			" #",
			"#",
			"####"};
		var z2 = new[] {
			"####",
			"   #",
			"  # ",
			" #  ",
			"#   ",
			"####"};

		await Assert.That(ComputeCharacterHash(z2, 4, 6, 0, GetPixel)).IsEqualTo(ComputeCharacterHash(z1, 4, 6, 0, GetPixel));
	}

	[Test]
	public async Task HashingStringsAndArraysProducesSameResults()
	{
		var inputStr = new string[] {
			" ##  #  # ###  ###  ###   ##  #  # ####",
			"#  # #  # #  # #  # #  # #  # #  #    #",
			"#  # #### #  # #  # #  # #  # #  #   # ",
			"#### #  # ###  ###  ###  #### #  #  #  ",
			"#  # #  # #    # #  #    #  # #  # #   ",
			"#  # #  # #    #  # #    #  #  ##  ####"};

		var inputArr = new char[39, 6];

		for (var i = 0; i < inputStr.Length; i++) {
			for (var j = 0; j < inputStr[i].Length; j++) {
				inputArr[j, i] = inputStr[i][j];
			}
		}

		await Assert.That(ComputeCharacterHash(inputArr, 4, 6, 0, GetPixel)).IsEqualTo(ComputeCharacterHash(inputStr, 4, 6, 00, GetPixel));
	}

	[Test]
	public async Task RecognizingStringsWorksCorrectly()
	{
		var inputStr = new string[] {
			" ##  #  # ###  ###  ###   ##  #  # ####",
			"#  # #  # #  # #  # #  # #  # #  #    #",
			"#  # #### #  # #  # #  # #  # #  #   # ",
			"#### #  # ###  ###  ###  #### #  #  #  ",
			"#  # #  # #    # #  #    #  # #  # #   ",
			"#  # #  # #    #  # #    #  #  ##  ####"};

		await Assert.That(Recognize(inputStr)).IsEqualTo("AHPRPAUZ");
	}

	[Test]
	public async Task RecognizingArraysWorksCorrectly()
	{
		var inputStr = new string[] {
			" ##  #  # ###  ###  ###   ##  #  # ####",
			"#  # #  # #  # #  # #  # #  # #  #    #",
			"#  # #### #  # #  # #  # #  # #  #   # ",
			"#### #  # ###  ###  ###  #### #  #  #  ",
			"#  # #  # #    # #  #    #  # #  # #   ",
			"#  # #  # #    #  # #    #  #  ##  ####"};

		var inputChar = new char[39, 6];

		for (var i = 0; i < inputStr.Length; i++) {
			for (var j = 0; j < inputStr[i].Length; j++) {
				inputChar[j, i] = inputStr[i][j];
			}
		}

		await Assert.That(Recognize(inputChar)).IsEqualTo("AHPRPAUZ");
	}
}
