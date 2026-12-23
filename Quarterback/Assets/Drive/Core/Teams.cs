namespace Quarterback
{
    public readonly struct Ratings
    {
        public readonly int Speed, Acceleration, Agility;
        public Ratings(int speed, int acceleration, int agility)
        {
            Speed = speed;
            Acceleration = acceleration;
            Agility = agility;
        }

        public Movement Profile(bool defender)
        {
            float pace = 1 + (Speed-82)*.005f;
            float cuts = 1 + (Agility-82)*.012f;
            float burst = 1 + (Acceleration-82)*.012f;
            return new Movement((defender ? 7.45f : 7.6f)*pace,18*cuts,
                (defender ? 24 : 16)*cuts,1.1f*burst,1/cuts,pace,burst);
        }
    }

    public sealed class Team
    {
        public readonly string Code, Name, Primary, Trim;
        public readonly string[] Offense, Defense;
        public readonly Ratings[] Receivers = new Ratings[5], Backs = new Ratings[6];
        public readonly int Protection, Rush;
        Team(string code, string name, string primary, string trim, string offense, string defense)
        {
            Code = code;
            Name = name;
            Primary = primary;
            Trim = trim;
            Offense = offense.Split('|');
            Defense = defense.Split('|');
            // Fictional scouting grades. Keep a team tendency plus individual variation.
            int seed = 0;
            foreach (char letter in code) seed = seed*256+letter;
            var rng = new System.Random(seed);
            Protection = rng.Next(66,100);
            Rush = rng.Next(66,100);
            void Grade(Ratings[] group)
            {
                int speed = rng.Next(74,91), burst = rng.Next(74,91), cuts = rng.Next(74,91);
                for (int i=0; i<group.Length; i++)
                    group[i] = new Ratings(speed+rng.Next(-9,10),burst+rng.Next(-9,10),cuts+rng.Next(-9,10));
            }
            Grade(Receivers);
            Grade(Backs);
        }

        // Each offseason one receiving role and one DB role change clubs.
        // An odd stride permutes all 32 teams without duplicating a player.
        public static Team ForSeason(int id,int year,int investment=0)
        {
            if (year<=1) return All[id];
            return new Team(id,year,investment);
        }

        Team(int id,int year,int investment)
        {
            Team basis=All[id];
            Code=basis.Code;
            Name=basis.Name;
            Primary=basis.Primary;
            Trim=basis.Trim;
            Offense=new string[5];
            Defense=new string[5];
            int moves=year-1;
            var form=new System.Random(unchecked(id*437+year*7919));
            int Vary(int value,int cap=4) => System.Math.Clamp(value+form.Next(-cap,cap+1),60,99);
            Protection=System.Math.Clamp(Vary(basis.Protection,9)+investment,60,99);
            Rush=Vary(basis.Rush,9);
            Ratings Adjust(Ratings r) => new Ratings(Vary(r.Speed),Vary(r.Acceleration),Vary(r.Agility));
            for (int i=0;i<5;i++)
            {
                int turns=moves/5+(i<moves%5 ? 1 : 0);
                var receiver=All[(id+turns*(3+i*2))&31];
                var back=All[(id+turns*(11+i*2))&31];
                int age=Age(year,i);
                int generation=(turns+1)/3;
                string Rookie(string original,int source)
                {
                    if(generation==0) return original;
                    string prefix=original.Split(' ')[0];
                    int serial=source*5+i;
                    return $"{prefix} {(char)('A'+serial/16)}. {Surnames[serial%16]} {generation}";
                }
                Offense[i]=Rookie(receiver.Offense[i],(id+turns*(3+i*2))&31);
                Defense[i]=Rookie(back.Defense[i],(id+turns*(11+i*2))&31);
                Ratings Develop(Ratings r,int bonus)
                {
                    int delta=bonus-System.Math.Abs(27-age);
                    int Grade(int value)=>System.Math.Clamp(Vary(value)+delta+3,60,99);
                    return new Ratings(Grade(r.Speed),Grade(r.Acceleration),Grade(r.Agility));
                }
                Receivers[i]=Develop(receiver.Receivers[i],investment/2);
                Backs[i]=Develop(back.Backs[i],0);
            }
            Backs[5]=Adjust(basis.Backs[5]);
        }

        static readonly string[] Surnames={"Young","Vale","Jones","Cole","Bell","Woods","King","Banks",
            "Nash","Hill","Frost","Stone","Reed","Hall","Gray","Brooks"};
        public static int Age(int year,int slot)=>21+(year+8-slot)%15;

        public Trait Role(int i)
        {
            int n=0;
            foreach (char ch in Offense[i]) n=(31*n+ch)%997;
            return (Trait)(n%6);
        }

        public Movement ReceiverProfile(int i,float spot,double clock)
        {
            var r=Receivers[i];
            Trait role=Role(i);
            bool special=role==Trait.RedZone && spot>=80 || role==Trait.Clutch && clock<=120;
            float pace=1+(r.Speed-82)*.005f;
            float cuts=1+(r.Agility-82)*.012f+(role==Trait.Technician ? .21f : 0);
            float burst=1+(r.Acceleration-82)*.012f+(special ? .26f : 0);
            return new Movement(7.6f*pace*(role==Trait.Burner ? 1.07f : 1),18*cuts,16*cuts,
                1.1f*burst,1/cuts,pace*(role==Trait.Runner ? 1.12f : 1),burst);
        }

        // All-time lineups. The offensive order matches the five passing buttons.
        public static readonly Team[] All =
        {
            new("ARI","Arizona Cardigans","97233F","FFB612",
                "WR Larry Fitsgerald|WR Anquan Boldinova|WR Roy Greenbean|WR DeAndre Hopscotch|TE Jackie Smite",
                "CB Patrick Peterman|CB Aeneas Millions|CB Night Train Plane|S Larry Whiskers|S Budda Bakeries"),
            new("ATL","Atlanta Talons","A71930","101820",
                "WR Julio Cones|WR Roddy Bright|WR Andre Risotto|WR Terance Mathiscope|TE Tony Gonezalez",
                "CB Deion Sandals|CB Brent Crimes|CB Ray Buckle|S Scott Carrot|S Jessie Plates"),
            new("BAL","Baltimore Raisins","241773","9E7C0C",
                "WR Derrick Masonry|WR Torrey Myth|WR Zay Flours|TE Todd Heapster|TE Mark Andchews",
                "CB Marlon Humphries|CB Chris McAlisterine|CB Jimmy Smirk|S Ed Read|S Kyle Hamiltown"),
            new("BUF","Buffalo Belles","00338D","C60C30",
                "WR Andre Reads|WR Eric Molds|WR James Lofty|WR Stefon Digs|TE Dawson Knocks",
                "CB Tre Whiteout|CB Nate Clementsauce|CB Butch Bird|S Micah Seek|S Jordan Borer"),
            new("CAR","Carolina Pantries","0085CA","101820",
                "WR Steve Smiff|WR Moose Muhammad|WR DJ More|WR Ted Grin|TE Greg Oldson",
                "CB Josh Normal|CB Chris Gambleton|CB Jaycee Hornet|S Mike Mint|S Kurt Colemanite"),
            new("CHI","Chicago Pears","0B162A","C83803",
                "WR Harlon Hilltop|WR Johnny Morriscode|WR Alshon Geoffrey|WR Brandon Martian|TE Mike Ditkaffe",
                "CB Charles Tillmanic|CB Kyle Fullerhouse|CB Jaylon Johnscone|S Gary Fence|S Eddie Action"),
            new("CIN","Cincinnati Bagels","FB4F14","101820",
                "WR Chad Ocho Nacho|WR AJ Greens|WR Ja'Marr Race|WR Tee Mittens|TE Tyler Eiffel",
                "CB Ken Rileup|CB Lemar Parish|CB Leon Hallway|S Jessie Baits|S Reggie Nelsonic"),
            new("CLE","Cleveland Clowns","311D00","FF3C00",
                "WR Dante Gluefingers|WR Paul Warfielding|WR Josh Garden|TE Ozzie Newsroom|TE David Njokester",
                "CB Hanford Dixonary|CB Frank Minifield|CB Denzel Wardrobe|S Thom Dardenia|S Eric Turmeric"),
            new("DAL","Dallas Cowbells","003594","869397",
                "WR Michael Swervin|WR Drew Pears|WR Dez Giant|WR CeeDee Jam|TE Jason Mitten",
                "CB Mel Rental|CB Deion Sandersault|CB Trevon Twigs|S Darren Goodson|S Cliff Harness"),
            new("DEN","Denver Banjos","FB4F14","002244",
                "WR Rod Myth|WR Demaryius Promise|WR Ed McCatchery|WR Lionel Sailor|TE Shannon Sharpie",
                "CB Champ Daily|CB Chris Hairless|CB Pat Certain|S Steve Atwaterpark|S Dennis Smirk"),
            new("DET","Detroit Limes","0076B6","B0B7BC",
                "WR Calvin Megajohn|WR Herman S'more|WR Golden Plate|WR Amon-Ra Sunbrown|TE Sam LaPortal",
                "CB Lem Barneyard|CB Dick Nightlane|CB Darius Sleigh|S Yale Library|S Glover Quinjet"),
            new("GB","Green Bay Snackers","203731","FFB612",
                "WR Don Hutsonic|WR Sterling Sharpen|WR Jordy Melon|WR Davante Atoms|TE Mark Chimera",
                "CB Herb Adderlytic|CB Charles Woodsman|CB Jaire Alexanderplatz|S LeRoy Butlerfly|S Nick Collisions"),
            new("HOU","Houston Textans","03202F","A71930",
                "WR Andre Jetson|WR DeAndre Hops|WR Nico Callins|WR Tank Deli|TE Owen Manuals",
                "CB Johnathan Joust|CB Kareem Jackal|CB Derek Stinglebee|S Justin Reidbook|S Jalen Petrie Dish"),
            new("IND","Indianapolis Bolts","002C5F","A2AAAD",
                "WR Marvin Hairison|WR Reggie Train|WR TY Hilltop|WR Raymond Berryjam|TE Dallas Clarkwork",
                "CB Bobby Boydant|CB Vontae Daze|CB Kenny Mooring|S Bob Sandbags|S Antoine BetheaTree"),
            new("JAX","Jacksonville Jagwires","006778","D7A22A",
                "WR Jimmy Swift|WR Keenan McCardio|WR Allen Robinhood|WR Brian Thumbs Jr|TE Marcedes Lewisville",
                "CB Jalen Ramsee|CB Rashean Mathquiz|CB AJ Bouillon|S Donovin Dariusaurus|S Deon Granted"),
            new("KC","Kansas City Chefs","E31837","FFB81C",
                "WR Otis Trailer|WR Tyreek Thrill|WR Dwayne Bowtie|TE Travis Kelsey|TE Tony Goalsalez",
                "CB Emmitt Tomb|CB Albert Lewiskey|CB Marcus Peterspan|S Eric Berryblast|S Deron Cherryade"),
            new("LV","Las Vegas Radishes","101820","A5ACAF",
                "WR Tim Crown|WR Fred Bulletproof|WR Cliff Brunch|TE Dave Cashew|TE Todd Christenmas",
                "CB Willie Brownie|CB Lester Haystack|CB Mike Haymaze|S Jack Tater|S Charles Hoodson"),
            new("LAC","Los Angeles Charters","0080C6","FFC20E",
                "WR Lance Alworthit|WR Charlie Joinerup|WR Keenan Alien|WR Wes Chandelier|TE Antonio Gatesway",
                "CB Gill Bird|CB Quentin Jammerjam|CB Antonio Chrome|S Eric Waddle|S Derwin Games"),
            new("LAR","Los Angeles Yams","003594","FFA300",
                "WR Isaac Brucelee|WR Torry Bolt|WR Cooper Cup|WR Puka Nacooler|TE Tyler Higbeezie",
                "CB Night Train Lanes|CB LeRoy Irwin|CB Jalen Ramsay|S Nolan Chrome|S Eddie Meadow"),
            new("MIA","Miami Doll Fins","008E97","FC4C02",
                "WR Mark Superduper|WR Mark Claytown|WR Nat Moor|WR Jaylen Paddle|TE Keith Jackfruit",
                "CB Xavien Howhard|CB Sam MadisonAve|CB Pat Certain Sr|S Jake Scottfree|S Dick Andersonic"),
            new("MIN","Minnesota Violets","4F2683","FFC62F",
                "WR Randy Floss|WR Cris Carton|WR Justin Jetstream|WR Adam Feeling|TE Kyle Reindeer",
                "CB Bobby Bryantree|CB Xavier Roads|CB Antoine Winfieldgoal|S Paul Kraut|S Harrison Smite"),
            new("NE","New England Parrots","002244","C60C30",
                "WR Randy Boss|TE Kronk|WR West Walker|WR Dion Trunk|WR Jewels",
                "CB Ty Lawn|CB Asante Samples|CB Stephon Gillmore|S Rodney Hairison|S Devin McCourtyard"),
            new("NO","New Orleans Paints","101820","D3BC8D",
                "WR Marques Coleslaw|WR Michael Thumbs|WR Joe Hornpipe|WR Eric Martini|TE Jimmy Grahamcrack",
                "CB Marshon Lattimoreish|CB Mike McKnees|CB Tracy Portal|S Sammy Knightlight|S Roman Harperoon"),
            new("NYG","New York Clients","0B2265","A71930",
                "WR Odell Catchum|WR Victor Cruise|WR Amani Toomerang|WR Hakeem Kicks|TE Mark Bavarian",
                "CB Jason Seahorn|CB Corey Websterbook|CB Mark Haynestack|S Emlen Tunnel|S Landon Callins"),
            new("NYJ","New York Pets","125740","101820",
                "WR Don Mayday|WR Al Toonup|WR Wayne Chrebetzel|WR Garrett Winslow|TE Mickey Shuleruler",
                "CB Darrel Revisland|CB Sauce Gardener|CB Aaron Glennwood|S Jamal Atoms|S Victor Greenery"),
            new("PHI","Philadelphia Beagles","004C54","A5ACAF",
                "WR Harold Carmike|WR DeSean Jackflash|WR AJ Brownie|WR DeVonta Smooth|TE Zach Hurts",
                "CB Eric Allenkey|CB Troy Vintage|CB Darius Slayride|S Brian Dawggins|S Malcolm Jingles"),
            new("PIT","Pittsburgh Peelers","101820","FFB612",
                "WR Hines Mustard|WR Lynn Swanlake|WR John Stallworthit|WR Antonio Browntown|TE Heath Millertime",
                "CB Mel Blunt|CB Rod Woodshed|CB Ike Tailor|S Troy Polamullet|S Minkah Fitzmagic"),
            new("SF","San Francisco Whiners","AA0000","B3995D",
                "WR Jerry Spice|WR Terrell Owns|WR Dwight Shark|WR Deebo Sandwich|TE George Skittle",
                "CB Jimmy Johnsonville|CB Eric Wrong|CB Deion Sandcastle|S Ronnie Lotto|S Merton Planks"),
            new("SEA","Seattle Squeakhawks","002244","69BE28",
                "WR Steve Largesse|WR Doug Baldwind|WR Tyler Pocket|WR DK Metcalzone|TE Jimmy Gram",
                "CB Richard Sureman|CB Marcus Truffle|CB Devon Weatherspork|S Earl Promise|S Kam Chancellorino"),
            new("TB","Tampa Bay Buckaroos","D50A0A","34302B",
                "WR Mike Heavens|WR Chris Goodwin|WR Mark Carrierbag|WR Vincent Jetson|TE Cam Bratwurst",
                "CB Ronde Barberchair|CB Donnie Abrahamster|CB Aqib Taliberty|S John Pinch|S Antoine Winshield"),
            new("TEN","Tennessee Tins","0C2340","4B92DB",
                "WR Ernest Givensback|WR Drew Hilltop|WR Derrick Mace|WR AJ Brownout|TE Delanie Jogger",
                "CB Cris Dishmanic|CB Samari Roller|CB Cortland Finnagain|S Kevin Byyard|S Michael Griffon"),
            new("WAS","Washington Commandos","5A1414","FFB612",
                "WR Art Monkfish|WR Gary Shark|WR Santana Sauce|WR Terry McScary|TE Chris Cooler",
                "CB Darrell Greens|CB Champ Bailiff|CB Pat Fisherman|S Sean Tailor|S Ken Houstown")
        };
    }
}
