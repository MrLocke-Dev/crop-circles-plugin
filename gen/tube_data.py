# GrowTube's videos and Shorts, written once and printed for both the plugin (C#) and the design canvas (JS),
# so the two always say the same words. {top}/{low} are the plugin's live strain names, [STRAIN] on the canvas.
import json, sys
VIDEOS = [
 ("tube_1.png", "Planter boxes 101 (big yields)", "8:42", "Planters", 274, "1 day ago", 12, "Large planters hold 9 plants and small ones hold 3. Fill every spot and build them under a roof."),
 ("tube_2.png", "NEVER let your plants dry out", "6:15", "Watering", 411, "2 days ago", 18, "Thirsty plants grow slow and dry ones wither. Fill the planter with water and top it up every visit."),
 ("tube_3.png", "Light and heat hacks", "11:03", "Light", 548, "3 days ago", 21, "Plants want plenty of light and a warm spot. Grow indoors under ceiling lights and keep a heater close in the snow."),
 ("tube_4.png", "Genes explained: G Y H W X", "14:27", "Genes", 685, "4 days ago", 25, "G grows faster, Y yields more and H handles the cold. W drinks more water and X does nothing, so breed them out."),
 ("tube_5.png", "Why {top} clones are worth it", "9:58", "Clones", 822, "5 days ago", 33, "Skip the seed lottery. Buy clones at the clone shop and plant the strain you want straight away."),
 ("tube_6.png", "How to sell like a pro (Dealer PC)", "7:31", "Selling", 959, "6 days ago", 40, "Sit at a dealer PC and open silkroad.onion in Toke Browser. Sell one deal at a time for the best price, or all at once for less."),
 ("tube_7.png", "Large vs small planters: which wins?", "10:12", "Planters", 196, "1 week ago", 9, "A large planter grows 9 plants in one box and a small one grows 3. Go large if you have the space."),
 ("tube_8.png", "Sprinklers vs water jugs", "5:48", "Watering", 233, "2 weeks ago", 11, "A sprinkler fed by a water pump keeps a whole room watered. Jugs work too, but you have to keep coming back."),
 ("tube_9.png", "One ceiling light, nine plants", "12:40", "Light", 307, "3 weeks ago", 14, "Hang a ceiling light over a large planter and all 9 plants get light, day or night."),
 ("tube_10.png", "Breeding the perfect six-gene plant", "16:05", "Genes", 512, "1 month ago", 27, "Plant your best clone in the middle with better ones round it. Keep the seedlings that come out with more G and Y."),
 ("tube_11.png", "Every strain ranked by yield", "13:22", "Clones", 438, "1 month ago", 19, "{top} yields the most and {low} the least. Pick the strain that pays back its clones the fastest."),
 ("tube_12.png", "Bags vs boxes: which deal pays most?", "8:09", "Selling", 366, "2 months ago", 16, "A bag pays the most per gram, a box shifts the most buds in one go. Sell small when you have the time."),
]
SHORTS = [("Watering in 5 seconds", 41), ("Rate my grow out of 10", 63), ("When the raid hits your grow", 88), ("POV: you forgot to water", 57)]
def cs(s): return json.dumps(s)
if sys.argv[1] == 'cs':
    print('        private static readonly TubeVideo[] TubeVideos =\n        {')
    for v in VIDEOS:
        print(f'            new TubeVideo {{ Cover = {cs(v[0])}, Title = {cs(v[1])}, Len = {cs(v[2])}, Topic = {cs(v[3])}, ViewsK = {v[4]}, Ago = {cs(v[5])}, LikesK = {v[6]}, Desc = {cs(v[7])} }},')
    print('        };')
    print('        private static readonly string[] TubeShortTitles = { ' + ', '.join(cs(s[0]) for s in SHORTS) + ' };')
    print('        private static readonly int[] TubeShortLikesK = { ' + ', '.join(str(s[1]) for s in SHORTS) + ' };')
else:
    fix = lambda s: s.replace('{top}', '[STRAIN]').replace('{low}', '[STRAIN]')
    print('const TUBE_VIDEOS = ' + json.dumps([dict(cover=v[0], title=fix(v[1]), len=v[2], topic=v[3], viewsK=v[4], ago=v[5], likesK=v[6], desc=fix(v[7])) for v in VIDEOS]) + ';')
    print('const TUBE_SHORTS = ' + json.dumps([dict(title=s[0], likesK=s[1]) for s in SHORTS]) + ';')
