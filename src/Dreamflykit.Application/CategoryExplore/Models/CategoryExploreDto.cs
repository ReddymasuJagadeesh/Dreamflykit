namespace Dreamflykit.Application.CategoryExplore.Models;

public sealed class CategoryExploreItemDto
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public string IconEmoji { get; set; } = "📁";
    public string ImageUrl { get; set; } = "/images/study-hub/test-pic-placeholder.svg";
    public bool IsUploadingSoon { get; set; } = true;
    public int DisplayOrder { get; set; } = 1;
    public bool IsActive { get; set; } = true;
    public List<string> Subcategories { get; set; } = new();
    public string ImportantNote { get; set; } = string.Empty;
}

public sealed class CategoryExploreTrustBadgeDto
{
    public string Icon { get; set; } = "⭐";
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
}

public sealed class CategoryExploreHeroDto
{
    public string HeroTitle { get; set; } = string.Empty;
    public string HeroSubtitle { get; set; } = string.Empty;
    public string HeroPillText { get; set; } = string.Empty;
    public string HeroImageUrl { get; set; } = "/images/study-hub/test-pic-placeholder.svg";
    public bool IsUploadingSoon { get; set; } = true;
    public bool FestivalThemeEnabled { get; set; } = false;
    public string FestivalThemeText { get; set; } = string.Empty;
    public List<CategoryExploreTrustBadgeDto> TrustBadges { get; set; } = new()
    {
        new() { Icon = "⭐", Title = "Quality Products", Subtitle = "Handpicked for Students" },
        new() { Icon = "📦", Title = "Affordable Bundles", Subtitle = "Save More, Study More" },
        new() { Icon = "🔒", Title = "Secure Checkout", Subtitle = "Multiple Payment Options" },
        new() { Icon = "🚚", Title = "Fast & Reliable Delivery", Subtitle = "To Your Doorstep" }
    };
}

public sealed class CategoryExploreHubDto
{
    public string HubSlug { get; set; } = string.Empty;
    public string HubName { get; set; } = string.Empty;
    public string IconEmoji { get; set; } = "🎓";
    public bool IsEnabled { get; set; } = true;
    public CategoryExploreHeroDto Hero { get; set; } = new();
    public List<CategoryExploreItemDto> Categories { get; set; } = new();
}

public sealed class CategoryExploreRegistryDto
{
    public Dictionary<string, CategoryExploreHubDto> Hubs { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public CategoryExploreHubDto? GetHub(string? slug)
    {
        if (string.IsNullOrWhiteSpace(slug)) return null;
        var clean = slug.Trim().ToLowerInvariant().Replace('_', '-');
        if (clean == "luggage" || clean == "luggage-suitcases") clean = "luggage-bags";
        if (clean == "sports") clean = "sports-hub";
        if (clean == "gaming") clean = "gaming-hub";
        if (clean == "premium") clean = "premium-hub";
        if (clean == "books" || clean == "storybooks") clean = "story-books";
        if (clean == "kitchen" || clean == "kitchen-appliances") clean = "kitchen-appliances";
        if (clean == "healthcare" || clean == "health") clean = "health-care";
        if (clean == "foods" || clean == "groceries" || clean == "grocery") clean = "food";
        if (clean == "travel") clean = "travel-gear";
        if (clean == "mobile") clean = "mobiles";
        if (clean == "electronic") clean = "electronics";
        if (clean == "appliance") clean = "appliances";
        if (clean == "room") clean = "room-living";

        if (Hubs.TryGetValue(clean, out var hub) && hub != null)
        {
            return hub;
        }
        return null;
    }

    public static CategoryExploreRegistryDto CreateDefaultRegistry()
    {
        var registry = new CategoryExploreRegistryDto();

        // 1. STUDY ESSENTIALS (6 categories)
        registry.Hubs["study-essentials"] = new CategoryExploreHubDto
        {
            HubSlug = "study-essentials",
            HubName = "Study Essentials",
            IconEmoji = "🎓",
            Hero = new CategoryExploreHeroDto
            {
                HeroTitle = "Study Essentials",
                HeroSubtitle = "Verified university student supplies, study tools & campus gear.",
                HeroPillText = "STUDY ESSENTIALS"
            },
            Categories = new List<CategoryExploreItemDto>
            {
                new()
                {
                    Id = "study_1",
                    Name = "Stationery & Study Supplies",
                    Slug = "stationery-study-supplies",
                    Subtitle = "Notebooks, pens, highlighters and daily university study gear.",
                    IconEmoji = "✏️",
                    DisplayOrder = 1,
                    Subcategories = new List<string>
                    {
                        "Notebooks and writing pads",
                        "Pens, pencils and erasers",
                        "Highlighters and permanent markers",
                        "Sticky notes and page flags",
                        "File folders and document organizers",
                        "Staplers, punchers and paper clips",
                        "Scientific geometry sets and scales"
                    },
                    ImportantNote = "University-approved notebooks, leak-proof pens, and archival organizers certified for international academic submissions."
                },
                new()
                {
                    Id = "study_2",
                    Name = "Tech for study",
                    Slug = "tech-for-study",
                    Subtitle = "Calculators, headphones, hard drives, USB hubs & power accessories.",
                    IconEmoji = "💻",
                    DisplayOrder = 2,
                    Subcategories = new List<string>
                    {
                        "Scientific and financial calculators",
                        "Noise-cancelling study headphones",
                        "External hard drives and SSDs",
                        "USB hubs, adapters and dongles",
                        "Laptop stands and ergonomic risers",
                        "Wireless keyboards and silent mice",
                        "Surge protectors and multi-plug extension cords"
                    },
                    ImportantNote = "Check your faculty exam regulations for approved scientific calculator models (CAS vs non-CAS)."
                },
                new()
                {
                    Id = "study_3",
                    Name = "Document & Organization",
                    Slug = "document-organization",
                    Subtitle = "Passport wallets, secure visa files, portfolios & document vaults.",
                    IconEmoji = "📁",
                    DisplayOrder = 3,
                    Subcategories = new List<string>
                    {
                        "Waterproof passport and visa wallets",
                        "Multi-pocket certificate files and folders",
                        "Expandable accordion file organizers",
                        "Fire-resistant document pouches",
                        "Label makers and index dividers",
                        "ID card holders and campus lanyards"
                    },
                    ImportantNote = "Always carry original academic transcripts, I-20/CAS letters, and vaccination records in a waterproof document vault in your cabin baggage."
                },
                new()
                {
                    Id = "study_4",
                    Name = "Desk & Room Study Essentials",
                    Slug = "desk-room-study-essential",
                    Subtitle = "Desk lamps, cable organizers, organizers & study room comfort.",
                    IconEmoji = "🛋️",
                    DisplayOrder = 4,
                    Subcategories = new List<string>
                    {
                        "Eye-care LED desk lamps with USB charging",
                        "Desk pads and oversized mousemats",
                        "Cable management clips and sleeves",
                        "Desk drawer organizers and pen stands",
                        "Ergonomic memory foam seat cushions",
                        "Book stands and document holders"
                    },
                    ImportantNote = "Equip your study corner with flicker-free natural light to prevent eye fatigue during late-night exam prep."
                },
                new()
                {
                    Id = "study_5",
                    Name = "College & Campus Essentials",
                    Slug = "college-campus-essentials",
                    Subtitle = "Ergonomic student backpacks, water bottles, ID holders & locks.",
                    IconEmoji = "🎒",
                    DisplayOrder = 5,
                    Subcategories = new List<string>
                    {
                        "Water-resistant laptop backpacks with USB port",
                        "Insulated stainless steel water bottles",
                        "TSA numerical combination locker locks",
                        "Compact travel umbrellas",
                        "Insulated lunch boxes and snack bags",
                        "Locker organizers and hanging shelves"
                    },
                    ImportantNote = "Choose backpacks with padded shoulder straps and dedicated shock-absorbing laptop compartments."
                },
                new()
                {
                    Id = "study_6",
                    Name = "Online Classes & Productivity",
                    Slug = "online-classes-productivity",
                    Subtitle = "HD webcams, noise-canceling mic headsets, planners & study timers.",
                    IconEmoji = "🖥️",
                    DisplayOrder = 6,
                    Subcategories = new List<string>
                    {
                        "Full HD 1080p webcams with privacy shutter",
                        "USB noise-cancelling microphone headsets",
                        "Ring lights and video conferencing lighting",
                        "Academic daily planners and habit trackers",
                        "Pomodoro mechanical study timers",
                        "Blue light blocking computer glasses"
                    },
                    ImportantNote = "Dedicated microphone headsets significantly reduce background dormitory echo in Zoom/Teams lectures."
                }
            }
        };

        // 2. FASHION (10 categories)
        registry.Hubs["fashion"] = new CategoryExploreHubDto
        {
            HubSlug = "fashion",
            HubName = "Fashion",
            IconEmoji = "👗",
            Hero = new CategoryExploreHeroDto
            {
                HeroTitle = "Fashion Collection",
                HeroSubtitle = "Contemporary campus style, university apparel, and premium student wardrobe.",
                HeroPillText = "CAMPUS FASHION"
            },
            Categories = new List<CategoryExploreItemDto>
            {
                new()
                {
                    Id = "fash_1",
                    Name = "Men Clothing",
                    Slug = "men-clothing",
                    Subtitle = "T-Shirts, casual shirts, jeans, chinos & tailored campus wear.",
                    IconEmoji = "👔",
                    DisplayOrder = 1,
                    Subcategories = new List<string>
                    {
                        "T-Shirts & Polos",
                        "Casual & Formal Shirts",
                        "Jeans & Denim",
                        "Trousers & Chinos",
                        "Hoodies & Sweatshirts",
                        "Jackets & Overcoats",
                        "Sweaters & Cardigans",
                        "Innerwear & Thermals"
                    },
                    ImportantNote = "Pack versatile neutral layers (navy, charcoal, beige) that can easily mix and match across all academic and social settings."
                },
                new()
                {
                    Id = "fash_2",
                    Name = "Women Clothing",
                    Slug = "women-clothing",
                    Subtitle = "Tops, denim, formal wear, dresses & cozy campus layers.",
                    IconEmoji = "👗",
                    DisplayOrder = 2,
                    Subcategories = new List<string>
                    {
                        "Tops & Tees",
                        "Shirts & Blouses",
                        "Jeans & Jeggings",
                        "Trousers & Formal Pants",
                        "Sweatshirts & Hoodies",
                        "Jackets & Trench Coats",
                        "Dresses & Jumpsuits",
                        "Thermals & Warm Innerwear"
                    },
                    ImportantNote = "Prioritize breathable fabrics with stretch for classroom comfort and long study sessions in the university library."
                },
                new()
                {
                    Id = "fash_3",
                    Name = "Men Footwear",
                    Slug = "men-footwear",
                    Subtitle = "Sneakers, formal oxfords, loafers & walking campus shoes.",
                    IconEmoji = "👟",
                    DisplayOrder = 3,
                    Subcategories = new List<string>
                    {
                        "Everyday Walking Sneakers",
                        "Formal Oxford & Derby Shoes",
                        "Casual Loafers & Slip-ons",
                        "Running & Gym Shoes",
                        "Waterproof Chelsea Boots",
                        "Sliders & Dorm Slippers"
                    },
                    ImportantNote = "Campuses abroad require 8,000–12,000 daily steps. Ensure memory foam cushioning and anti-slip rubber soles."
                },
                new()
                {
                    Id = "fash_4",
                    Name = "Women Footwear",
                    Slug = "women-footwear",
                    Subtitle = "Comfort sneakers, ankle boots, flats & formal footwear.",
                    IconEmoji = "👠",
                    DisplayOrder = 4,
                    Subcategories = new List<string>
                    {
                        "Walking Sneakers & Chunky Trainers",
                        "Ankle Boots & Winter Boots",
                        "Ballet Flats & Loafers",
                        "Formal Block Heels",
                        "Sport Running Shoes",
                        "Dorm & House Slippers"
                    },
                    ImportantNote = "Water-resistant treated soles protect your feet during sudden rain showers between lecture halls."
                },
                new()
                {
                    Id = "fash_5",
                    Name = "Watches",
                    Slug = "watches",
                    Subtitle = "Classic analog, chronograph, minimal & campus timepieces.",
                    IconEmoji = "⌚",
                    DisplayOrder = 5,
                    Subcategories = new List<string>
                    {
                        "Minimalist Analog Watches",
                        "Stainless Steel Chronographs",
                        "Leather Strap Casual Watches",
                        "Smart Hybrid Timepieces",
                        "Water-Resistant Sports Watches"
                    },
                    ImportantNote = "Standard analog watches are strictly required in university exam halls where digital smartwatches are barred."
                },
                new()
                {
                    Id = "fash_6",
                    Name = "Sunglasses",
                    Slug = "sunglasses",
                    Subtitle = "UV400 polarized shades, aviators, wayfarers & cat-eye frames.",
                    IconEmoji = "🕶️",
                    DisplayOrder = 6,
                    Subcategories = new List<string>
                    {
                        "Polarized Classic Aviators",
                        "Square & Wayfarer Sunglasses",
                        "Retro Round & Clubmaster",
                        "Sports UV Wraparound Shades",
                        "Blue-light & UV Dual Lenses"
                    },
                    ImportantNote = "Always choose UV400 rated lenses to block 100% of UVA and UVB radiation during sunny campus days."
                },
                new()
                {
                    Id = "fash_7",
                    Name = "Caps & Hats",
                    Slug = "caps-hats",
                    Subtitle = "Baseball caps, knit beanies, bucket hats & sun visors.",
                    IconEmoji = "🧢",
                    DisplayOrder = 7,
                    Subcategories = new List<string>
                    {
                        "Cotton Twill Baseball Caps",
                        "Merino Wool & Knit Beanies",
                        "Streetwear Bucket Hats",
                        "Thermal Trapper Hats",
                        "Sun Visors & Running Caps"
                    },
                    ImportantNote = "A merino wool beanie is an essential winter item that retains warmth even when slightly damp from snow."
                },
                new()
                {
                    Id = "fash_8",
                    Name = "Belts & Wallets",
                    Slug = "belts-wallets",
                    Subtitle = "Genuine leather belts, reversible straps & RFID-blocking wallets.",
                    IconEmoji = "👛",
                    DisplayOrder = 8,
                    Subcategories = new List<string>
                    {
                        "Reversible Leather Belts",
                        "RFID-Blocking Bifold Wallets",
                        "Slim Card Holders & Money Clips",
                        "Canvas Webbed Casual Belts",
                        "Passport Wallets & Neck Pouches"
                    },
                    ImportantNote = "RFID-blocking wallets protect contactless credit and university student ID cards from electronic skimming."
                },
                new()
                {
                    Id = "fash_9",
                    Name = "Socks",
                    Slug = "socks",
                    Subtitle = "Cushioned ankle socks, thermal wool crew & dress socks.",
                    IconEmoji = "🧦",
                    DisplayOrder = 9,
                    Subcategories = new List<string>
                    {
                        "Cushioned Athletic Ankle Socks",
                        "Merino Wool Thermal Crew Socks",
                        "Breathable Cotton Formal Socks",
                        "No-Show Loafer Liners",
                        "Compression Flight Socks"
                    },
                    ImportantNote = "Graduated compression socks reduce deep vein thrombosis risk and leg fatigue on 10+ hour international flights."
                },
                new()
                {
                    Id = "fash_10",
                    Name = "Accessories",
                    Slug = "accessories",
                    Subtitle = "Scarves, gloves, cufflinks, ties & campus jewelry.",
                    IconEmoji = "🎒",
                    DisplayOrder = 10,
                    Subcategories = new List<string>
                    {
                        "Cashmere & Wool Blend Scarves",
                        "Touchscreen Warm Winter Gloves",
                        "Formal Silk Ties & Pocket Squares",
                        "Cufflinks & Tie Clips",
                        "Minimalist Campus Jewelry & Bracelets"
                    },
                    ImportantNote = "Touchscreen-compatible fingertips on winter gloves allow mobile phone use without exposing hands to freezing temperatures."
                }
            }
        };

        // 3. TRAVEL GEAR (10 categories)
        registry.Hubs["travel-gear"] = new CategoryExploreHubDto
        {
            HubSlug = "travel-gear",
            HubName = "Travel Gear",
            IconEmoji = "✈",
            Hero = new CategoryExploreHeroDto
            {
                HeroTitle = "Travel Gear & Luggage",
                HeroSubtitle = "TSA-approved suitcases, durable backpacks, and international journey gear.",
                HeroPillText = "GLOBAL TRAVEL"
            },
            Categories = new List<CategoryExploreItemDto>
            {
                new() { Id = "trv_1", Name = "Hard Suitcases", Slug = "hard-suitcases", Subtitle = "Polycarbonate & polypropylene scratch-resistant spinners.", IconEmoji = "🧳", DisplayOrder = 1, Subcategories = new() { "28-Inch Large Check-In Spinners", "24-Inch Medium Check-In", "20-Inch Cabin Carry-Ons", "Aluminum Frame Armor Trolleys", "Luggage Sets of 3" }, ImportantNote = "Ensure checked bags comply with the 23kg standard weight allowance of international airlines." },
                new() { Id = "trv_2", Name = "Soft Luggage", Slug = "soft-luggage", Subtitle = "Expandable ballistic nylon & polyester wheeled trolleys.", IconEmoji = "💼", DisplayOrder = 2, Subcategories = new() { "Expandable Check-In Trolleys", "Softside Cabin Bags", "Lightweight Two-Wheel Rollers", "Garment Bags for Suits" } },
                new() { Id = "trv_3", Name = "Cabin & Duffle Bags", Slug = "cabin-duffle-bags", Subtitle = "Weekender duffles, gym holdalls & overnight bags.", IconEmoji = "👜", DisplayOrder = 3, Subcategories = new() { "Wheeled Duffle Bags", "Foldable Travel Holdalls", "Waterproof Sports Duffles", "Gym & Weekend Bags" } },
                new() { Id = "trv_4", Name = "Travel Backpacks", Slug = "travel-backpacks", Subtitle = "Ergonomic 40L flight backpacks with laptop sleeves.", IconEmoji = "🎒", DisplayOrder = 4, Subcategories = new() { "40L Carry-On Flight Backpacks", "Anti-Theft Commuter Backpacks", "Hiking & Trekking Rucksacks", "Rolling Wheeled Backpacks" } },
                new() { Id = "trv_5", Name = "Neck Pillows & Eye Masks", Slug = "neck-pillows-eye-masks", Subtitle = "Memory foam 360° support pillows & 3D blackout masks.", IconEmoji = "😴", DisplayOrder = 5, Subcategories = new() { "Memory Foam Ergonomic Pillows", "Inflatable Travel Neck Pillows", "3D Contoured Blackout Eye Masks", "Flight Noise-Cancelling Earplugs" } },
                new() { Id = "trv_6", Name = "Packing Cubes", Slug = "packing-cubes", Subtitle = "Compression organizers and garment sorting cubes.", IconEmoji = "📦", DisplayOrder = 6, Subcategories = new() { "Compression Packing Cube Sets", "Shoe Bags with Breathable Mesh", "Dirty Laundry Pouches", "Undergarment & Bra Organizers" } },
                new() { Id = "trv_7", Name = "TSA Locks & Belts", Slug = "tsa-locks-belts", Subtitle = "Certified 3-digit combination locks and luggage straps.", IconEmoji = "🔒", DisplayOrder = 7, Subcategories = new() { "TSA Accepted Keyless Locks", "Heavy-Duty Luggage Cross Straps", "Luggage Tag Sets with ID Privacy", "Digital Luggage Weighing Scales" } },
                new() { Id = "trv_8", Name = "Universal Travel Adapters", Slug = "travel-adapters", Subtitle = "All-in-one UK/US/EU/AU plugs with high-wattage USB-C.", IconEmoji = "🔌", DisplayOrder = 8, Subcategories = new() { "All-in-One Global Adapters (150+ Countries)", "65W GaN Fast Charging Adapters", "Voltage Converters 220V to 110V", "Multi-Port Travel Power Strips" } },
                new() { Id = "trv_9", Name = "Toiletry & Wash Bags", Slug = "toiletry-bags", Subtitle = "Hanging cosmetic organizers & TSA leakproof bottles.", IconEmoji = "🧴", DisplayOrder = 9, Subcategories = new() { "Hanging Waterproof Toiletry Kits", "Clear TSA 100ml Liquid Travel Bottles", "Dry-Wet Separation Wash Bags", "Silicone Leakproof Travel Tubes" } },
                new() { Id = "trv_10", Name = "Passport Wallets & Pouches", Slug = "passport-wallets", Subtitle = "Family passport holders and concealed travel security belts.", IconEmoji = "🛂", DisplayOrder = 10, Subcategories = new() { "RFID Concealed Money Belts", "Multi-Passport Family Organizers", "Neck Stash Travel Pouches", "Document Travel Portfolios" } }
            }
        };

        // Also alias luggage-bags to same data
        registry.Hubs["luggage-bags"] = registry.Hubs["travel-gear"];

        // 4. MOBILES (10 categories)
        registry.Hubs["mobiles"] = new CategoryExploreHubDto
        {
            HubSlug = "mobiles",
            HubName = "Mobiles",
            IconEmoji = "📱",
            Hero = new CategoryExploreHeroDto
            {
                HeroTitle = "Smartphone Hub",
                HeroSubtitle = "Official unlocked 5G smartphones, power accessories, and flagship tech.",
                HeroPillText = "MOBILE WORLD"
            },
            Categories = new List<CategoryExploreItemDto>
            {
                new() { Id = "mob_1", Name = "Flagship Smartphones", Slug = "flagship-smartphones", Subtitle = "Apple iPhone, Samsung Galaxy Ultra & Google Pixel.", IconEmoji = "⭐", DisplayOrder = 1, Subcategories = new() { "Apple iPhone 16 & 15 Series", "Samsung Galaxy S24 & S23 Series", "Google Pixel 9 & 8 Pro", "OnePlus 12 & Flagship 5G" }, ImportantNote = "Ensure the device is factory unlocked with multi-band 5G/eSIM support for seamless use on foreign cellular networks." },
                new() { Id = "mob_2", Name = "5G Gaming Phones", Slug = "5g-gaming-phones", Subtitle = "High refresh rate, vapor chamber cooling & flagship chipsets.", IconEmoji = "🎮", DisplayOrder = 2, Subcategories = new() { "POCO F & X 5G Series", "iQOO Neo & Pro Series", "ASUS ROG Gaming Smartphones", "Nothing Phone (2a) & Phone 2" } },
                new() { Id = "mob_3", Name = "Studio Camera Kings", Slug = "camera-phones", Subtitle = "OIS sensors, periscope zoom & 4K cinematic portrait video.", IconEmoji = "📸", DisplayOrder = 3, Subcategories = new() { "vivo X & V Series Pro", "OPPO Reno & Find Series", "realme GT & Pro Series", "Xiaomi Ultra Series" } },
                new() { Id = "mob_4", Name = "Top Value 5G", Slug = "budget-5g-phones", Subtitle = "Affordable 5G smartphones with 5000mAh batteries.", IconEmoji = "⚡", DisplayOrder = 4, Subcategories = new() { "motorola G & Edge Series", "REDMI Note 5G Series", "Samsung Galaxy M & A Series", "realme Narzo Series" } },
                new() { Id = "mob_5", Name = "Foldable & Flip Phones", Slug = "foldable-flip-phones", Subtitle = "Compact clamshell folds and multitasking book-style devices.", IconEmoji = "📱", DisplayOrder = 5, Subcategories = new() { "Galaxy Z Flip & Z Fold", "Motorola Razr Ultra", "OnePlus Open" } },
                new() { Id = "mob_6", Name = "Mobile Cases & Covers", Slug = "cases-covers", Subtitle = "Military-grade drop protection and clear MagSafe cases.", IconEmoji = "🛡️", DisplayOrder = 6, Subcategories = new() { "Shockproof Armor Cases", "Slim Clear MagSafe Cases", "Leather Wallet Flip Covers", "Silicone Soft Touch Covers" } },
                new() { Id = "mob_7", Name = "Screen Protectors", Slug = "screen-protectors", Subtitle = "9H tempered glass, privacy filters & matte screen films.", IconEmoji = "💎", DisplayOrder = 7, Subcategories = new() { "9H Edge-to-Edge Tempered Glass", "Anti-Spy Privacy Screen Guards", "Matte Anti-Glare Screen Protectors", "Camera Lens Protectors" } },
                new() { Id = "mob_8", Name = "Fast Chargers & Adapters", Slug = "chargers-adapters", Subtitle = "GaN high-speed chargers, 65W/100W PD wall plugs.", IconEmoji = "🔌", DisplayOrder = 8, Subcategories = new() { "GaN 65W & 100W Multi-Port Chargers", "Apple 20W/30W USB-C Adapters", "SuperVOOC / Turbo Fast Chargers", "MagSafe Wireless Charging Pads" } },
                new() { Id = "mob_9", Name = "High-Capacity Power Banks", Slug = "power-banks", Subtitle = "10000mAh & 20000mAh airline-approved portable batteries.", IconEmoji = "🔋", DisplayOrder = 9, Subcategories = new() { "20000mAh 65W Laptop Power Banks", "10000mAh Pocket Magnetic Power Banks", "Wireless Fast Charge Power Banks" }, ImportantNote = "Lithium power banks under 100Wh (approx 27000mAh) are allowed only in carry-on baggage, never in checked baggage." },
                new() { Id = "mob_10", Name = "Cables & Car Mounts", Slug = "cables-mounts", Subtitle = "Braided USB-C to USB-C cables and magnetic car docks.", IconEmoji = "🔗", DisplayOrder = 10, Subcategories = new() { "100W Braided USB-C to USB-C Cables", "MFi-Certified Lightning Cables", "Magnetic Dashboard Car Mounts", "Audio Dongles & Headphone Adapters" } }
            }
        };

        // 5. ELECTRONICS (10 categories)
        registry.Hubs["electronics"] = new CategoryExploreHubDto
        {
            HubSlug = "electronics",
            HubName = "Electronics",
            IconEmoji = "💻",
            Hero = new CategoryExploreHeroDto
            {
                HeroTitle = "Electronics & Gadgets",
                HeroSubtitle = "Laptops, audio gear, smartwatches, and computing essentials for student life.",
                HeroPillText = "DIGITAL CAMPUS"
            },
            Categories = new List<CategoryExploreItemDto>
            {
                new() { Id = "elc_1", Name = "Laptops", Slug = "laptops", Subtitle = "MacBooks, ultra-thin ultrabooks & powerful student notebooks.", IconEmoji = "💻", DisplayOrder = 1, Subcategories = new() { "Apple MacBook Air & Pro", "Intel Core i5 & i7 Ultrabooks", "AMD Ryzen Performance Laptops", "2-in-1 Touchscreen Laptops", "Gaming & Engineering Laptops" } },
                new() { Id = "elc_2", Name = "Audio & Headphones", Slug = "audio-headphones", Subtitle = "Active noise cancelling over-ear headphones and true wireless earbuds.", IconEmoji = "🎧", DisplayOrder = 2, Subcategories = new() { "Over-Ear ANC Headphones (Sony/Bose)", "True Wireless Earbuds (AirPods/Galaxy)", "Neckband Bluetooth Earphones", "Compact Bluetooth Campus Speakers" } },
                new() { Id = "elc_3", Name = "Smartwatches & Bands", Slug = "smartwatches", Subtitle = "Health tracking, GPS sports watches & smart notification devices.", IconEmoji = "⌚", DisplayOrder = 3, Subcategories = new() { "Apple Watch Series & SE", "Samsung Galaxy Watch", "Garmin & Fitbit Fitness Trackers", "Affordable Bluetooth Calling Watches" } },
                new() { Id = "elc_4", Name = "Computer Accessories", Slug = "computer-accessories", Subtitle = "Wireless mice, mechanical keyboards, webcams & monitor arms.", IconEmoji = "🖱️", DisplayOrder = 4, Subcategories = new() { "Silent Wireless Mice", "Compact Mechanical Keyboards", "Full HD Webcams with Mic", "Ergonomic Monitor Arms & Stands", "Laptop Cooling Pads" } },
                new() { Id = "elc_5", Name = "Storage Devices", Slug = "storage-devices", Subtitle = "Portable high-speed SSDs, external hard drives & high-capacity flash drives.", IconEmoji = "💾", DisplayOrder = 5, Subcategories = new() { "1TB & 2TB Portable SSDs (1050MB/s)", "2TB to 5TB External Hard Drives", "USB 3.2 High-Speed Flash Drives", "MicroSD & SD Cards for Cameras" } },
                new() { Id = "elc_6", Name = "Personal Grooming", Slug = "grooming", Subtitle = "Cordless beard trimmers, electric shavers & hair dryers.", IconEmoji = "✂️", DisplayOrder = 6, Subcategories = new() { "Multi-Grooming Beard Trimmers", "Rotary & Foil Electric Shavers", "Ionic Compact Hair Dryers", "Hair Straighteners & Stylers" } },
                new() { Id = "elc_7", Name = "Tablets & E-Readers", Slug = "tablets-ereaders", Subtitle = "Apple iPad, Android tablets & Kindle paperwhite readers.", IconEmoji = "📱", DisplayOrder = 7, Subcategories = new() { "Apple iPad & Apple Pencil", "Samsung Galaxy Tab", "Amazon Kindle Paperwhite", "Stylus Pens & Tablet Keyboard Folios" } },
                new() { Id = "elc_8", Name = "Power Banks & Backup", Slug = "power-banks-backup", Subtitle = "High-speed power banks and portable laptop power supplies.", IconEmoji = "🔋", DisplayOrder = 8, Subcategories = new() { "65W USB-C PD Laptop Power Banks", "20000mAh Fast Charging Banks", "10000mAh Magnetic Wireless Banks" } },
                new() { Id = "elc_9", Name = "Cables, Hubs & Adapters", Slug = "chargers-cables", Subtitle = "Multi-port USB-C hubs, HDMI adapters & GaN charging docks.", IconEmoji = "🔌", DisplayOrder = 9, Subcategories = new() { "7-in-1 & 9-in-1 USB-C Hubs", "HDMI 4K Monitor Cable Adapters", "100W GaN Charging Stations", "Braided Long USB-C Cables" } },
                new() { Id = "elc_10", Name = "Smart Home & Study Lighting", Slug = "smart-home", Subtitle = "Smart bulbs, voice assistants & desk lighting.", IconEmoji = "💡", DisplayOrder = 10, Subcategories = new() { "Smart Wi-Fi LED Bulbs", "Amazon Echo & Google Nest Mini", "Smart Plug Sockets with Timer", "ScreenBar Monitor Light Bars" } }
            }
        };

        // 6. APPLIANCES (10 categories)
        registry.Hubs["appliances"] = new CategoryExploreHubDto
        {
            HubSlug = "appliances",
            HubName = "Appliances",
            IconEmoji = "🔌",
            Hero = new CategoryExploreHeroDto
            {
                HeroTitle = "Home & Campus Appliances",
                HeroSubtitle = "Refrigerators, washing machines, heating, cooling, and room essentials.",
                HeroPillText = "SMART LIVING"
            },
            Categories = new List<CategoryExploreItemDto>
            {
                new() { Id = "app_1", Name = "Refrigerators", Slug = "refrigerators", Subtitle = "Single door compact fridges, frost-free double door & minibar units.", IconEmoji = "🧊", DisplayOrder = 1, Subcategories = new() { "Compact Mini Dorm Refrigerators (45L-90L)", "Single Door 190L Inverter Refrigerators", "Double Door Frost-Free Refrigerators", "Convertible Inverter Refrigerators" } },
                new() { Id = "app_2", Name = "Air Conditioners", Slug = "air-conditioners", Subtitle = "Split inverter ACs, portable air conditioners & window units.", IconEmoji = "❄️", DisplayOrder = 2, Subcategories = new() { "1 Ton 5-Star Inverter Split ACs", "1.5 Ton Convertible Inverter ACs", "Portable Rolling Air Conditioners", "Hot & Cold All-Weather ACs" } },
                new() { Id = "app_3", Name = "Washing Machines", Slug = "washing-machines", Subtitle = "Fully automatic front load & top load washers with hygiene steam.", IconEmoji = "🧺", DisplayOrder = 3, Subcategories = new() { "Front Load Inverter Washers (6-8kg)", "Top Load Fully Automatic Washers", "Washer Dryer Combos", "Semi-Automatic Compact Washers" } },
                new() { Id = "app_4", Name = "Microwaves & Ovens", Slug = "microwaves", Subtitle = "Solo microwaves, grill & convection ovens for quick dorm meals.", IconEmoji = "🍲", DisplayOrder = 4, Subcategories = new() { "Solo Microwaves for Reheating", "Grill Microwaves for Toasting", "Convection Ovens with Auto-Cook", "OTG Oven-Toaster-Grillers" } },
                new() { Id = "app_5", Name = "Vacuum Cleaners", Slug = "vacuum-cleaners", Subtitle = "Cordless stick vacuums, robotic mops & handheld cleaners.", IconEmoji = "🧹", DisplayOrder = 5, Subcategories = new() { "Cordless Stick Vacuum Cleaners", "Robot Vacuum & Mop Cleaners", "Handheld Bed & Sofa Vacuums", "Wet & Dry Drum Vacuums" } },
                new() { Id = "app_6", Name = "Geysers & Water Heaters", Slug = "geysers", Subtitle = "Instant water heaters and 15L-25L storage water geysers.", IconEmoji = "🚿", DisplayOrder = 6, Subcategories = new() { "Instant 3L Compact Geysers", "15L & 25L Energy Efficient Storage Geysers", "Immersion Water Heater Rods" } },
                new() { Id = "app_7", Name = "Room Heaters", Slug = "room-heaters", Subtitle = "Oil-filled radiators, ceramic PTC fan heaters & halogen warmers.", IconEmoji = "🔥", DisplayOrder = 7, Subcategories = new() { "Oil-Filled Radiator (OFR) Heaters", "Ceramic PTC Tower Fan Heaters", "Quartz & Halogen Instant Heaters" } },
                new() { Id = "app_8", Name = "Inverters & Home UPS", Slug = "inverters", Subtitle = "Pure sine wave inverters and tubular battery backup systems.", IconEmoji = "⚡", DisplayOrder = 8, Subcategories = new() { "Pure Sine Wave Inverters (900VA-1500VA)", "Short & Tall Tubular Batteries", "Solar Inverter Hybrid Systems" } },
                new() { Id = "app_9", Name = "Air Purifiers", Slug = "air-purifiers", Subtitle = "HEPA H13 air filters for allergy relief and smoke purification.", IconEmoji = "🍃", DisplayOrder = 9, Subcategories = new() { "H13 True HEPA Room Air Purifiers", "Smart Air Purifiers with App Monitoring", "Compact Desk & Car Air Purifiers" } },
                new() { Id = "app_10", Name = "Irons & Garment Steamers", Slug = "irons-garment-care", Subtitle = "Handheld travel steamers and non-stick dry & steam irons.", IconEmoji = "👔", DisplayOrder = 10, Subcategories = new() { "Handheld Foldable Garment Steamers", "Heavy-Duty Steam Irons", "Lightweight Non-Stick Dry Irons" } }
            }
        };

        // 7. KITCHEN APPLIANCES (10 categories)
        registry.Hubs["kitchen-appliances"] = new CategoryExploreHubDto
        {
            HubSlug = "kitchen-appliances",
            HubName = "Kitchen Appliances",
            IconEmoji = "🍳",
            Hero = new CategoryExploreHeroDto
            {
                HeroTitle = "Kitchen & Dining Appliances",
                HeroSubtitle = "Mixers, air fryers, induction cooktops, and compact student cooking appliances.",
                HeroPillText = "CAMPUS CHEF"
            },
            Categories = new List<CategoryExploreItemDto>
            {
                new() { Id = "ktc_1", Name = "Mixer Grinders & Blenders", Slug = "mixer-grinders", Subtitle = "750W heavy-duty grinders, smoothie blenders & chutney jars.", IconEmoji = "🍹", DisplayOrder = 1, Subcategories = new() { "750W 3-Jar Mixer Grinders", "Nutri-Bullet Personal Smoothie Blenders", "Compact 2-Jar Everyday Mixers", "Handheld Immersion Stick Blenders" } },
                new() { Id = "ktc_2", Name = "Air Fryers", Slug = "air-fryers", Subtitle = "Oil-free 360° rapid air convection fryers & digital ovens.", IconEmoji = "🍟", DisplayOrder = 2, Subcategories = new() { "4L-6L Digital Air Fryers", "12L Dual Basket Air Fryer Ovens", "Manual Compact Air Fryers" } },
                new() { Id = "ktc_3", Name = "Electric Kettles", Slug = "electric-kettles", Subtitle = "1.5L to 1.8L auto cut-off stainless steel and glass kettles.", IconEmoji = "🫖", DisplayOrder = 3, Subcategories = new() { "1.8L Stainless Steel Rapid Boil Kettles", "Borosilicate Glass LED Kettles", "Collapsible Silicone Travel Kettles", "Multi-Cook Kettles for Noodles & Eggs" } },
                new() { Id = "ktc_4", Name = "Induction Cooktops", Slug = "induction-cooktops", Subtitle = "2000W push-button induction stoves with pre-set menus.", IconEmoji = "🍳", DisplayOrder = 4, Subcategories = new() { "2000W Smart Preset Induction Cooktops", "Infrared Cooktops (All Cookware Compatible)", "Slim Touch-Control Induction Plates" } },
                new() { Id = "ktc_5", Name = "Chimneys", Slug = "chimneys", Subtitle = "Filterless motion-sensor chimneys with auto-clean tech.", IconEmoji = "💨", DisplayOrder = 5, Subcategories = new() { "60cm Filterless Motion Sensor Chimneys", "Curved Glass Touch Chimneys", "Baffle Filter High-Suction Chimneys" } },
                new() { Id = "ktc_6", Name = "Water Purifiers", Slug = "water-purifiers", Subtitle = "RO+UV+UF mineral water purifiers with copper enrichment.", IconEmoji = "💧", DisplayOrder = 6, Subcategories = new() { "RO + UV + MTDS Multi-Stage Purifiers", "Under-the-Sink Compact RO Units", "Gravity Non-Electric Water Purifiers" } },
                new() { Id = "ktc_7", Name = "Sandwich & Toast Makers", Slug = "sandwich-makers", Subtitle = "Non-stick panini grills and automatic pop-up toasters.", IconEmoji = "🥪", DisplayOrder = 7, Subcategories = new() { "Non-Stick Grill Sandwich Makers", "2-Slice Automatic Pop-Up Toasters", "Waffle & Panini 3-in-1 Makers" } },
                new() { Id = "ktc_8", Name = "Coffee Makers", Slug = "coffee-makers", Subtitle = "Drip coffee brewers, espresso machines & French presses.", IconEmoji = "☕", DisplayOrder = 8, Subcategories = new() { "Espresso & Cappuccino Machines", "Automatic Drip Coffee Makers", "Classic French Press & Pour-Over", "Electric Milk Frothers" } },
                new() { Id = "ktc_9", Name = "Dishwashers", Slug = "dishwashers", Subtitle = "Countertop 8-place and freestanding 14-place dishwashers.", IconEmoji = "🍽️", DisplayOrder = 9, Subcategories = new() { "12-14 Place Freestanding Dishwashers", "Countertop Compact Dorm Dishwashers", "Intensive Kadhai Wash Dishwashers" } },
                new() { Id = "ktc_10", Name = "Food Processors & Choppers", Slug = "food-processors", Subtitle = "Electric vegetable choppers, dough kneaders & slicers.", IconEmoji = "🥗", DisplayOrder = 10, Subcategories = new() { "Electric Multi-Blade Vegetable Choppers", "All-in-One Master Food Processors", "Manual Hand-Pull Quick Choppers" } }
            }
        };

        // 8. BEAUTY (11 categories)
        registry.Hubs["beauty"] = new CategoryExploreHubDto
        {
            HubSlug = "beauty",
            HubName = "Beauty",
            IconEmoji = "💄",
            Hero = new CategoryExploreHeroDto
            {
                HeroTitle = "Beauty & Personal Care",
                HeroSubtitle = "Skincare, makeup, fragrance, hair care, and dermatologically verified cosmetics.",
                HeroPillText = "VERIFIED BEAUTY"
            },
            Categories = new List<CategoryExploreItemDto>
            {
                new() { Id = "bpc_1", Name = "Makeup", Slug = "makeup", Subtitle = "Foundations, concealers, lipsticks, mascaras & palettes.", IconEmoji = "💄", DisplayOrder = 1, Subcategories = new() { "Liquid Foundations & BB Creams", "Matte & Hydrating Lipsticks", "Waterproof Eyeliners & Mascaras", "Eyeshadow Palettes & Highlighters", "Makeup Brushes & Sponges" } },
                new() { Id = "bpc_2", Name = "Skin", Slug = "skin", Subtitle = "Sunscreen gels, face serums, moisturizers & cleansers.", IconEmoji = "✨", DisplayOrder = 2, Subcategories = new() { "SPF 50+ Matte Sunscreens", "Hyaluronic & Niacinamide Serums", "Oil-Free Daily Moisturizers", "Gentle Foaming Face Washes", "Under-Eye Creams & Dark Circle Serums" } },
                new() { Id = "bpc_3", Name = "Hair", Slug = "hair", Subtitle = "Sulfate-free shampoos, conditioners, masks & scalp tonics.", IconEmoji = "💇", DisplayOrder = 3, Subcategories = new() { "Anti-Dandruff & Sulfate-Free Shampoos", "Deep Hydration Hair Conditioners", "Rosemary & Argan Hair Oils", "Heat Protection Serums & Sprays" } },
                new() { Id = "bpc_4", Name = "Fragrance", Slug = "fragrance", Subtitle = "Long-lasting Eau de Parfums, body mists & roll-ons.", IconEmoji = "🌸", DisplayOrder = 4, Subcategories = new() { "Men's Luxury Eau de Parfum", "Women's Floral & Amber Perfumes", "Fresh Daily Body Mists", "Alcohol-Free Pocket Roll-Ons" } },
                new() { Id = "bpc_5", Name = "Bath & Body", Slug = "bath-body", Subtitle = "Moisturizing body washes, scrubs, lotions & soaks.", IconEmoji = "🧼", DisplayOrder = 5, Subcategories = new() { "Gentle Exfoliating Body Washes", "Deep Nourishing Body Lotions", "Sugar & Coffee Body Scrubs", "Foot Creams & Heel Balms" } },
                new() { Id = "bpc_6", Name = "Natural & Ayurvedic", Slug = "natural", Subtitle = "100% vegan, herbal & clean organic formulations.", IconEmoji = "🌿", DisplayOrder = 6, Subcategories = new() { "Pure Aloe Vera Gels", "Kumkumadi & Ubtan Face Packs", "Organic Cold-Pressed Oils", "Herbal Lip Balms" } },
                new() { Id = "bpc_7", Name = "Mom & Baby", Slug = "mom-baby", Subtitle = "Tear-free shampoos, diaper rash creams & gentle wipes.", IconEmoji = "👶", DisplayOrder = 7, Subcategories = new() { "Tear-Free Baby Body Washes", "Gentle Baby Lotions & Oils", "Pure Water Wet Wipes", "Hypoallergenic Baby Powders" } },
                new() { Id = "bpc_8", Name = "Health & Wellness", Slug = "health-wellness", Subtitle = "Collagen supplements, biotin gummies & herbal teas.", IconEmoji = "🧘", DisplayOrder = 8, Subcategories = new() { "Biotin & Hair Growth Gummies", "Marine Collagen Peptides", "Organic Green Teas & Infusions", "Daily Essential Multivitamins" } },
                new() { Id = "bpc_9", Name = "Men's Grooming", Slug = "men", Subtitle = "Beard oils, charcoal face washes & post-shave balms.", IconEmoji = "🧔", DisplayOrder = 9, Subcategories = new() { "Beard Softener Oils & Balms", "Activated Charcoal Face Cleansers", "Cooling After-Shave Lotions", "Hair Styling Wax & Pomades" } },
                new() { Id = "bpc_10", Name = "Beauty Appliances", Slug = "appliances", Subtitle = "Hair dryers, curlers, epilators & facial massagers.", IconEmoji = "💨", DisplayOrder = 10, Subcategories = new() { "Ceramic Hair Straighteners", "Ionic Fast-Dry Hair Blowers", "Cordless Facial Massagers & Gua Sha", "Ladies Epilators & Trimmers" } },
                new() { Id = "bpc_11", Name = "Mini Travel Kits", Slug = "minis", Subtitle = "TSA-approved pocket skincare, shampoos & perfumes.", IconEmoji = "✈", DisplayOrder = 11, Subcategories = new() { "Travel-Size Mini Skincare Sets", "Mini Pocket Perfumes", "Flight Travel Toiletry Combos" } }
            }
        };

        // 9. HEALTH CARE (10 categories)
        registry.Hubs["health-care"] = new CategoryExploreHubDto
        {
            HubSlug = "health-care",
            HubName = "Health Care",
            IconEmoji = "💊",
            Hero = new CategoryExploreHeroDto
            {
                HeroTitle = "Health & Medical Essentials",
                HeroSubtitle = "Verified first aid, health monitors, immunity boosters & student wellness supplies.",
                HeroPillText = "STUDENT WELLNESS"
            },
            Categories = new List<CategoryExploreItemDto>
            {
                new() { Id = "hlth_1", Name = "First Aid & Emergency", Slug = "first-aid-emergency", Subtitle = "Comprehensive travel first aid kits, bandages & antiseptics.", IconEmoji = "🩹", DisplayOrder = 1, Subcategories = new() { "International Student First Aid Kits", "Adhesive Bandages & Gauze Dressings", "Antiseptic Creams & Ointments", "Medical Scissors & Tweezers Sets", "Burn Relief Gel & Spray" } },
                new() { Id = "hlth_2", Name = "Health Monitors", Slug = "health-monitors", Subtitle = "Digital thermometers, BP monitors & fingertip pulse oximeters.", IconEmoji = "🩺", DisplayOrder = 2, Subcategories = new() { "Digital Fast-Read Thermometers", "Automatic Upper Arm BP Monitors", "Fingertip Pulse Oximeters (SpO2)", "Blood Glucose Monitoring Meters", "Digital Body Weight Scales" } },
                new() { Id = "hlth_3", Name = "Vitamins & Supplements", Slug = "vitamins-supplements", Subtitle = "Vitamin C, Zinc, Vitamin D3, B-Complex & Multivitamins.", IconEmoji = "💊", DisplayOrder = 3, Subcategories = new() { "Daily Complete Multivitamins", "Vitamin D3 60,000 IU & 2000 IU", "Vitamin C + Zinc Chewable Tablets", "B-Complex Energy Boosters", "Omega-3 Fish Oil Capsules" } },
                new() { Id = "hlth_4", Name = "Pain Relief & Topicals", Slug = "pain-relief", Subtitle = "Analgesic sprays, cooling patches & muscle gels.", IconEmoji = "🧊", DisplayOrder = 4, Subcategories = new() { "Fast-Acting Pain Relief Sprays", "Herbal Pain Relief Balms & Oils", "Hot & Cold Gel Compression Packs", "Medicated Heat Patches" } },
                new() { Id = "hlth_5", Name = "Personal Hygiene", Slug = "personal-hygiene", Subtitle = "Hand sanitizers, antibacterial wipes & face masks.", IconEmoji = "🧼", DisplayOrder = 5, Subcategories = new() { "70% Alcohol Travel Hand Sanitizers", "Antibacterial Disinfectant Wipes", "N95 Certified Protective Masks", "Intimate Wash & Hygiene Wipes" } },
                new() { Id = "hlth_6", Name = "Orthopedic Supports", Slug = "orthopedic-supports", Subtitle = "Knee braces, posture correctors, ankle & wrist supports.", IconEmoji = "🦴", DisplayOrder = 6, Subcategories = new() { "Adjustable Neoprene Knee Braces", "Upper Back Posture Correctors", "Elastic Ankle & Wrist Supports", "Ergonomic Lumbar Support Belts" } },
                new() { Id = "hlth_7", Name = "Eye, Ear & Dental Care", Slug = "eye-ear-dental", Subtitle = "Lubricating eye drops, saline rinses & sonic toothbrushes.", IconEmoji = "👁️", DisplayOrder = 7, Subcategories = new() { "Preservative-Free Lubricating Eye Drops", "Contact Lens Solutions & Cases", "Wax Dissolving Ear Drops", "Sonic Electric Toothbrushes & Flossers" } },
                new() { Id = "hlth_8", Name = "Digestive & Gut Health", Slug = "digestive-health", Subtitle = "Probiotics, antacids, ORS hydration salts & digestive enzymes.", IconEmoji = "🍵", DisplayOrder = 8, Subcategories = new() { "Electrolyte ORS Hydration Packs", "Daily Probiotics (10 Billion CFU)", "Antacid Effervescent Powders & Tablets", "Herbal Triphala & Fiber Supplements" } },
                new() { Id = "hlth_9", Name = "Cold, Cough & Flu", Slug = "cold-cough-flu", Subtitle = "Steam inhalers, throat lozenges & vapor rubs.", IconEmoji = "🧣", DisplayOrder = 9, Subcategories = new() { "Automatic Facial Steam Inhalers", "Medicated Herbal Throat Lozenges", "Menthol Vapor Chest Rubs", "Nasal Decongestant Sprays" } },
                new() { Id = "hlth_10", Name = "Sleep & Stress Relief", Slug = "sleep-stress-relief", Subtitle = "Melatonin gummies, chamomile teas & white noise sleep aids.", IconEmoji = "🌙", DisplayOrder = 10, Subcategories = new() { "Melatonin 3mg & 5mg Sleep Gummies", "Organic Chamomile & Lavender Teas", "Essential Oil Sleep Pillow Sprays", "Acupressure Sleep Eye Masks" } }
            }
        };

        // 10. FOOD & GROCERIES (10 categories)
        registry.Hubs["food"] = new CategoryExploreHubDto
        {
            HubSlug = "food",
            HubName = "Food",
            IconEmoji = "🍫",
            Hero = new CategoryExploreHeroDto
            {
                HeroTitle = "Food & Grocery Essentials",
                HeroSubtitle = "Ready-to-eat meals, instant snacks, Indian spices & authentic pantry favorites.",
                HeroPillText = "HOMESTYLE TASTE"
            },
            Categories = new List<CategoryExploreItemDto>
            {
                new() { Id = "fd_1", Name = "Ready to Eat Meals", Slug = "ready-to-eat", Subtitle = "Dal makhani, paneer butter masala, chole & heat-and-eat packs.", IconEmoji = "🍛", DisplayOrder = 1, Subcategories = new() { "Dal Makhani & Tadka Packs", "Paneer Butter Masala & Palak", "Rajma & Chole Rice Combos", "Vegetable Biryani Ready Pouches", "Instant Upma & Poha Breakfast" } },
                new() { Id = "fd_2", Name = "Instant Noodles & Pasta", Slug = "instant-noodles-pasta", Subtitle = "Maggi 2-minute noodles, spicy ramen & instant cup pasta.", IconEmoji = "🍜", DisplayOrder = 2, Subcategories = new() { "Classic Masala Instant Noodles", "Korean Spicy Ramen & Buldak", "Cup Noodles for Dorm Rooms", "Instant Cheese & Tomato Pasta" } },
                new() { Id = "fd_3", Name = "Snacks & Namkeen", Slug = "snacks-namkeen", Subtitle = "Bhujia, mixture, roasted makhanas, chips & crispy snacks.", IconEmoji = "🥨", DisplayOrder = 3, Subcategories = new() { "Aloo Bhujia & Bikaneri Sev", "Roasted Flavored Makhanas", "Khatta Meetha Namkeen Mix", "Potato Chips & Tortilla Crisps" } },
                new() { Id = "fd_4", Name = "Beverages & Drinks", Slug = "beverages-drinks", Subtitle = "Real fruit juices, cold drinks, iced teas & health drinks.", IconEmoji = "🥤", DisplayOrder = 4, Subcategories = new() { "Real Fruit Juices (Mixed/Mango)", "Sparkling Energy & Soft Drinks", "Lemon & Peach Iced Teas", "Malt Health Drinks (Horlicks/Bournvita)" } },
                new() { Id = "fd_5", Name = "Breakfast & Cereals", Slug = "breakfast-cereals", Subtitle = "Rolled oats, corn flakes, muesli & fruit granola.", IconEmoji = "🥣", DisplayOrder = 5, Subcategories = new() { "Instant Rolled Oats & Masala Oats", "Whole Grain Crunchy Muesli", "Honey & Almond Granola", "Corn Flakes & Chocos" } },
                new() { Id = "fd_6", Name = "Chocolates & Sweets", Slug = "chocolates-sweets", Subtitle = "Cadbury dairy milk, dark chocolate bars & packaged sweets.", IconEmoji = "🍫", DisplayOrder = 6, Subcategories = new() { "Milk & Dark Chocolate Bars", "Ferrero Rocher & Gift Boxes", "Tin Pack Gulab Jamun & Rasgulla", "Kaju Katli & Soan Papdi Packs" } },
                new() { Id = "fd_7", Name = "Spices & Cooking Essentials", Slug = "spices-cooking", Subtitle = "Turmeric, garam masala, chili powder, hing & curry mixes.", IconEmoji = "🌶️", DisplayOrder = 7, Subcategories = new() { "Authentic Turmeric & Red Chili Powders", "Royal Garam Masala & Biryani Mixes", "Pure Desi Ghee & Mustard Oil", "Cumin, Mustard & Whole Spices Combo" } },
                new() { Id = "fd_8", Name = "Dry Fruits & Nuts", Slug = "dry-fruits-nuts", Subtitle = "California almonds, cashews, raisins, walnuts & trail mix.", IconEmoji = "🥜", DisplayOrder = 8, Subcategories = new() { "Premium California Almonds", "Whole W240 Cashew Nuts", "Walnut Kernels & Afghan Raisins", "Nut & Seed Healthy Trail Mix" } },
                new() { Id = "fd_9", Name = "Tea & Premium Coffee", Slug = "tea-coffee", Subtitle = "Assam CTC tea, masala chai bags, instant & roast coffee.", IconEmoji = "☕", DisplayOrder = 9, Subcategories = new() { "Strong Assam CTC Tea Leaf", "Cardamom & Ginger Masala Chai Bags", "Instant Coffee Powders (Nescafe/Bru)", "Filter Coffee Chicory Blends" } },
                new() { Id = "fd_10", Name = "Biscuits & Cookies", Slug = "biscuits-cookies", Subtitle = "Digestive biscuits, butter cookies, cream & rusks.", IconEmoji = "🍪", DisplayOrder = 10, Subcategories = new() { "Wheat Digestive High-Fiber Biscuits", "Rich Butter Danish Cookies", "Choco-Chip & Cream Biscuits", "Crispy Elaichi Tea Rusks" } }
            }
        };

        // 11. ROOM & LIVING (10 categories)
        registry.Hubs["room-living"] = new CategoryExploreHubDto
        {
            HubSlug = "room-living",
            HubName = "Room & Living",
            IconEmoji = "🛋️",
            Hero = new CategoryExploreHeroDto
            {
                HeroTitle = "Room & Dorm Living",
                HeroSubtitle = "Bedding, study furniture, organizers, and cozy dorm room decor.",
                HeroPillText = "COMFORT DORM"
            },
            Categories = new List<CategoryExploreItemDto>
            {
                new() { Id = "rm_1", Name = "Bedding & Bed Sheets", Slug = "bedding-bed-sheets", Subtitle = "100% cotton twin XL sheets, fitted covers & pillowcase sets.", IconEmoji = "🛏️", DisplayOrder = 1, Subcategories = new() { "Twin XL Cotton Fitted Bed Sheets", "All-Season Microfiber Comforters", "Duvet Cover Sets with Pillowcases", "Waterproof Mattress Protectors" } },
                new() { Id = "rm_2", Name = "Pillows & Cushions", Slug = "pillows-cushions", Subtitle = "Memory foam sleeping pillows, backrests & throw cushions.", IconEmoji = "🪶", DisplayOrder = 2, Subcategories = new() { "Orthopedic Memory Foam Pillows", "Microfiber Fluffy Bed Pillows", "Reading Wedge Backrest Pillows", "Decorative Throw Cushion Sets" } },
                new() { Id = "rm_3", Name = "Desk Lamps & Lighting", Slug = "desk-lamps-lighting", Subtitle = "Clamp-on LED lamps, fairy lights & warm ambient lighting.", IconEmoji = "💡", DisplayOrder = 3, Subcategories = new() { "Dimmable LED Study Desk Lamps", "USB Powered Warm Fairy String Lights", "Motion Sensor Night Lights", "Color-Changing RGB Room LED Strips" } },
                new() { Id = "rm_4", Name = "Storage Boxes & Baskets", Slug = "storage-boxes", Subtitle = "Collapsible fabric bins, underbed storage & plastic drawers.", IconEmoji = "📦", DisplayOrder = 4, Subcategories = new() { "Under-Bed Rolling Storage Bags", "Collapsible Fabric Closet Bins", "Clear Stackable Plastic Drawer Boxes", "Over-the-Door Shoe Organizers" } },
                new() { Id = "rm_5", Name = "Laundry Hampers & Bags", Slug = "laundry-hampers", Subtitle = "Pop-up mesh laundry baskets, backpack hampers & dryer balls.", IconEmoji = "🧺", DisplayOrder = 5, Subcategories = new() { "Heavy-Duty Backpack Laundry Bags", "Collapsible Mesh Laundry Hampers", "Wool Dryer Balls for Soft Clothes", "Mesh Delicates Washing Bags" } },
                new() { Id = "rm_6", Name = "Study Desks & Chairs", Slug = "study-desks-chairs", Subtitle = "Ergonomic mesh chairs, foldable study tables & lap desks.", IconEmoji = "🪑", DisplayOrder = 6, Subcategories = new() { "Ergonomic Lumbar Mesh Office Chairs", "Foldable Bed Laptop Lap Desks", "Compact Dorm Study Writing Tables", "Memory Foam Seat & Backrest Cushions" } },
                new() { Id = "rm_7", Name = "Wall Decor & Clocks", Slug = "wall-decor-clocks", Subtitle = "Inspirational posters, cork notice boards & silent clocks.", IconEmoji = "🖼️", DisplayOrder = 7, Subcategories = new() { "Cork Bulletin & Felt Pin Boards", "Silent Sweep Minimalist Wall Clocks", "Motivational Framed Poster Sets", "Removable Damage-Free Command Hooks" } },
                new() { Id = "rm_8", Name = "Rugs & Door Mats", Slug = "rugs-mats", Subtitle = "Non-slip bedside shaggy rugs & absorbent bathroom mats.", IconEmoji = "🧶", DisplayOrder = 8, Subcategories = new() { "Soft Fluffy Bedside Shag Rugs", "Memory Foam Water Absorbent Bath Mats", "Heavy-Duty Welcome Door Mats", "Geometric Printed Area Rugs" } },
                new() { Id = "rm_9", Name = "Curtains & Window Blinds", Slug = "curtains-blinds", Subtitle = "Blackout thermal curtains and sheer window panels.", IconEmoji = "🪟", DisplayOrder = 9, Subcategories = new() { "100% Blackout Thermal Grommet Curtains", "Semi-Sheer White Sunlight Panels", "Tension Curtain Rods (No Drilling)" } },
                new() { Id = "rm_10", Name = "Room Air & Fragrance", Slug = "room-fragrance", Subtitle = "Ultrasonic aroma diffusers, scented soy candles & sprays.", IconEmoji = "🕯️", DisplayOrder = 10, Subcategories = new() { "Ultrasonic Essential Oil Diffusers", "Aromatherapy Soy Wax Scented Candles", "Natural Reed Diffuser Sticks", "Odor Eliminating Room Sprays" } }
            }
        };

        // 12. STORY BOOKS (10 categories)
        registry.Hubs["story-books"] = new CategoryExploreHubDto
        {
            HubSlug = "story-books",
            HubName = "Story Books",
            IconEmoji = "📚",
            Hero = new CategoryExploreHeroDto
            {
                HeroTitle = "BooksFlix Library & Story Books",
                HeroSubtitle = "Fiction, literature, academic reads, and bestselling campus paperbacks.",
                HeroPillText = "CAMPUS LIBRARY"
            },
            Categories = new List<CategoryExploreItemDto>
            {
                new() { Id = "sb_1", Name = "Campus & YA Fiction", Slug = "campus-ya-fiction", Subtitle = "Coming-of-age, university drama & student romance.", IconEmoji = "📖", DisplayOrder = 1, Subcategories = new() { "University Campus Life Fiction", "Young Adult Bestsellers", "Coming-of-Age Classics", "College Romance & Drama" } },
                new() { Id = "sb_2", Name = "Mystery & Thrillers", Slug = "mystery-thrillers", Subtitle = "Psychological suspense, detective whodunits & crime fiction.", IconEmoji = "🔍", DisplayOrder = 2, Subcategories = new() { "Psychological Suspense Thrillers", "Classic Detective Murder Mysteries", "Legal & Espionage Fiction", "Dark Academia Campus Thrillers" } },
                new() { Id = "sb_3", Name = "Sci-Fi & Fantasy", Slug = "scifi-fantasy", Subtitle = "Dystopian epics, space operas & high-magic worlds.", IconEmoji = "🚀", DisplayOrder = 3, Subcategories = new() { "Epic Fantasy Sagas", "Space Opera & Hard Sci-Fi", "Dystopian & Post-Apocalyptic", "Mythological Fiction & Legends" } },
                new() { Id = "sb_4", Name = "Self-Growth & Habits", Slug = "self-growth-habits", Subtitle = "Atomic habits, productivity, focus & mental wellness.", IconEmoji = "🧠", DisplayOrder = 4, Subcategories = new() { "Habit Formation & Discipline", "Focus, Deep Work & Time Management", "Mindset, Stoicism & Philosophy", "Financial Literacy for Students" } },
                new() { Id = "sb_5", Name = "Biographies & True Stories", Slug = "biographies-memoirs", Subtitle = "Memoirs of visionaries, scientists, leaders & changemakers.", IconEmoji = "👤", DisplayOrder = 5, Subcategories = new() { "Tech Founders & Innovators", "Historical Leaders & Statesmen", "Inspiring Female Memoirs", "Adventures & True Survival Stories" } },
                new() { Id = "sb_6", Name = "Manga & Graphic Novels", Slug = "manga-graphic-novels", Subtitle = "Shonen, seinen, Marvel/DC comics & illustrated classics.", IconEmoji = "🎨", DisplayOrder = 6, Subcategories = new() { "Bestselling Shonen Manga Series", "Award-Winning Graphic Memoirs", "Superhero Comic Books", "Light Novels with Illustrations" } },
                new() { Id = "sb_7", Name = "World Classics & Literature", Slug = "world-classics", Subtitle = "Shakespeare, Tolstoy, Orwell, Austen & timeless literary prose.", IconEmoji = "🏛️", DisplayOrder = 7, Subcategories = new() { "Penguin Classics Collection", "Victorian & Romantic Era Fiction", "Russian Philosophical Literature", "Modern 20th Century Classics" } },
                new() { Id = "sb_8", Name = "Business, Tech & Economics", Slug = "business-economics", Subtitle = "Startups, economics, behavioral finance & venture capital.", IconEmoji = "📈", DisplayOrder = 8, Subcategories = new() { "Startup Building & Zero to One", "Macroeconomics & World Trade", "Behavioral Economics & Psychology", "Leadership & Team Management" } },
                new() { Id = "sb_9", Name = "Poetry & Essays", Slug = "poetry-essays", Subtitle = "Contemporary verse, classical poetry anthologies & essay collections.", IconEmoji = "✍️", DisplayOrder = 9, Subcategories = new() { "Modern Spoken Word & Verse", "Classic Romantic Poetry Collections", "Philosophical & Critical Essays", "Letters & Journals of Famous Authors" } },
                new() { Id = "sb_10", Name = "Academic & Test Prep", Slug = "academic-test-prep", Subtitle = "GRE, GMAT, IELTS, TOEFL & international university study manuals.", IconEmoji = "📝", DisplayOrder = 10, Subcategories = new() { "Official GRE & GMAT Prep Guides", "IELTS & TOEFL Practice Tests", "University English & Grammar Manuals", "Academic Writing & Research Guides" } }
            }
        };

        // 13. PREMIUM HUB (10 categories)
        registry.Hubs["premium-hub"] = new CategoryExploreHubDto
        {
            HubSlug = "premium-hub",
            HubName = "Premium Hub",
            IconEmoji = "⭐",
            Hero = new CategoryExploreHeroDto
            {
                HeroTitle = "Premium & Luxury Hub",
                HeroSubtitle = "Signature accessories, luxury luggage, executive tech, and VIP campus living.",
                HeroPillText = "EXECUTIVE TIER"
            },
            Categories = new List<CategoryExploreItemDto>
            {
                new() { Id = "prm_1", Name = "Luxury Luggage", Slug = "luxury-luggage", Subtitle = "Anodized aluminum spinners & German engineered carry-ons.", IconEmoji = "🧳", DisplayOrder = 1, Subcategories = new() { "Aluminum Hard Shell Trolleys", "Ballistic Luxury Garment Spinners", "Leather Trim Executive Carry-Ons", "Luggage Sets with Lifetime Warranty" } },
                new() { Id = "prm_2", Name = "Executive Tech", Slug = "executive-tech", Subtitle = "Titanium ultrabooks, noise-canceling headsets & premium GaN docks.", IconEmoji = "💻", DisplayOrder = 2, Subcategories = new() { "High-End Carbon Fiber Laptops", "Bose & Sony Flagship Over-Ear ANC", "Thunderbolt 4 Docking Stations", "Precision 4K UHD Webcams" } },
                new() { Id = "prm_3", Name = "Signature Chronographs", Slug = "signature-watches", Subtitle = "Automatic mechanical movements & sapphire crystal timepieces.", IconEmoji = "⌚", DisplayOrder = 3, Subcategories = new() { "Swiss Movement Automatic Watches", "Sapphire Glass Chronographs", "Titanium Sports Diver Watches", "Italian Handcrafted Watch Cases" } },
                new() { Id = "prm_4", Name = "Designer Sunglasses", Slug = "designer-sunglasses", Subtitle = "Ray-Ban, Oakley, Tom Ford & luxury polarized shades.", IconEmoji = "🕶️", DisplayOrder = 4, Subcategories = new() { "Ray-Ban Polarized Wayfarers & Aviators", "Oakley Prizm High-Performance Shades", "Handmade Italian Acetate Frames", "Titanium Lightweight Sunglasses" } },
                new() { Id = "prm_5", Name = "Full-Grain Leather Goods", Slug = "leather-goods", Subtitle = "Handcrafted Tuscan leather messenger bags & bifold wallets.", IconEmoji = "💼", DisplayOrder = 5, Subcategories = new() { "Full-Grain Leather Briefcases", "Vegetable-Tanned Bifold Wallets", "Handmade Leather Belts", "Passport Travel Covers & Tags" } },
                new() { Id = "prm_6", Name = "Luxury Apparel", Slug = "luxury-apparel", Subtitle = "Pure cashmere sweaters, merino wool overcoats & tailored shirts.", IconEmoji = "🧥", DisplayOrder = 6, Subcategories = new() { "100% Mongolian Cashmere Sweaters", "Merino Wool Winter Overcoats", "Egyptian Giza Cotton Dress Shirts", "Hand-Tailored Blazers" } },
                new() { Id = "prm_7", Name = "Fine Writing Instruments", Slug = "fine-writing", Subtitle = "Fountain pens, gold-plated nibs & leather journal folios.", IconEmoji = "✒️", DisplayOrder = 7, Subcategories = new() { "Parker & Cross Gold-Plated Fountain Pens", "Refillable Rollerball Signature Pens", "Handmade Leather Journal Folios", "Archival Calligraphy Inks" } },
                new() { Id = "prm_8", Name = "VIP Travel Amenities", Slug = "vip-travel", Subtitle = "Cashmere flight blankets, memory foam suites & leather organizers.", IconEmoji = "✈", DisplayOrder = 8, Subcategories = new() { "Pure Cashmere Travel Blankets", "Ergonomic 360° Flight Sleep Suites", "RFID Travel Jewelry Vaults", "Designer Noise-Canceling Sleep Bands" } },
                new() { Id = "prm_9", Name = "Luxury Grooming", Slug = "luxury-grooming", Subtitle = "Safety razors, badger hair brushes & niche fragrances.", IconEmoji = "💈", DisplayOrder = 9, Subcategories = new() { "Double-Edge Safety Razor Sets", "Silvertip Badger Shaving Brushes", "Niche Artisanal Eau de Parfums", "Botanical Beard Conditioning Elixirs" } },
                new() { Id = "prm_10", Name = "VIP Student Starter Packs", Slug = "vip-starter-packs", Subtitle = "Curated luxury bundles for international university starters.", IconEmoji = "🎁", DisplayOrder = 10, Subcategories = new() { "Executive Master's Degree Welcome Kit", "Global Scholar Tech & Travel Pack", "Gold Edition Campus Comfort Suite" } }
            }
        };

        // 14. GAMING HUB (22 categories)
        registry.Hubs["gaming-hub"] = new CategoryExploreHubDto
        {
            HubSlug = "gaming-hub",
            HubName = "Gaming Hub",
            IconEmoji = "🎮",
            Hero = new CategoryExploreHeroDto
            {
                HeroTitle = "Gaming Hardware & Ecosystem",
                HeroSubtitle = "PlayStation, Xbox, Nintendo, handheld PCs, and pro esports gaming gear.",
                HeroPillText = "PRO GAMER"
            },
            Categories = new List<CategoryExploreItemDto>
            {
                new() { Id = "gm_1", Name = "PlayStation", Slug = "playstation", Subtitle = "PS5 Slim, DualSense controllers & games.", IconEmoji = "🎮", DisplayOrder = 1, Subcategories = new() { "PS5 Consoles (Disc & Digital)", "DualSense Wireless Controllers", "PS5 Exclusive Game Discs", "Pulse 3D Audio Headsets" } },
                new() { Id = "gm_2", Name = "Xbox", Slug = "xbox", Subtitle = "Xbox Series X, Series S & Game Pass.", IconEmoji = "🟢", DisplayOrder = 2, Subcategories = new() { "Xbox Series X (1TB 4K)", "Xbox Series S (512GB/1TB)", "Xbox Wireless Controllers", "Seagate Storage Expansion Cards" } },
                new() { Id = "gm_3", Name = "Nintendo", Slug = "nintendo", Subtitle = "Nintendo Switch OLED, Lite & Joy-Cons.", IconEmoji = "🔴", DisplayOrder = 3, Subcategories = new() { "Nintendo Switch OLED Model", "Nintendo Switch Lite Compact", "Joy-Con Pairs & Pro Controller", "Switch Carrying Cases & Grips" } },
                new() { Id = "gm_4", Name = "Steam Deck", Slug = "steam-deck", Subtitle = "Valve Steam Deck OLED & gaming docks.", IconEmoji = "🕹️", DisplayOrder = 4, Subcategories = new() { "Steam Deck OLED 512GB & 1TB", "USB-C Multi-Display Docks", "Protective Armor Grip Cases", "High-Speed MicroSD Cards" } },
                new() { Id = "gm_5", Name = "VR Gaming", Slug = "vr-gaming", Subtitle = "Meta Quest 3, PS VR2 & VR straps.", IconEmoji = "🥽", DisplayOrder = 5, Subcategories = new() { "Meta Quest 3 All-in-One Headsets", "PlayStation VR2 Horizon Bundle", "Elite Battery Head Straps", "VR Lens Protectors & Prescription Lenses" } },
                new() { Id = "gm_6", Name = "Steering Wheels", Slug = "steering-wheels", Subtitle = "Force feedback racing wheels & pedals.", IconEmoji = "🏎️", DisplayOrder = 6, Subcategories = new() { "Logitech G29 & G923 TrueForce", "Thrustmaster T300RS Force Feedback", "Manual 6-Speed Shifter Add-ons", "Foldable Wheel Stand Rigs" } },
                new() { Id = "gm_7", Name = "Preloaded Consoles", Slug = "preloaded-consoles", Subtitle = "Plug & play retro arcade sticks with 20K games.", IconEmoji = "🕹️", DisplayOrder = 7, Subcategories = new() { "4K HDMI Wireless Retro Sticks", "Pandora Box Multi-Game Arcades", "Classic 8-Bit & 16-Bit Nostalgia Boxes" } },
                new() { Id = "gm_8", Name = "ASUS ROG", Slug = "asus-rog", Subtitle = "ROG Ally handhelds, gaming laptops & peripherals.", IconEmoji = "💻", DisplayOrder = 8, Subcategories = new() { "ROG Ally Z1 Extreme Handhelds", "ROG Strix & Zephyrus Laptops", "ROG Wireless Gaming Mice & Keyboards" } },
                new() { Id = "gm_9", Name = "Lenovo Legion", Slug = "lenovo-legion", Subtitle = "Legion Go handhelds & gaming towers.", IconEmoji = "🖥️", DisplayOrder = 9, Subcategories = new() { "Lenovo Legion Go 8.8\" Handheld", "Legion Pro 5 & 7 Series Laptops", "Legion H500 Pro Gaming Headsets" } },
                new() { Id = "gm_10", Name = "Retro Gaming Arcade", Slug = "retro-gaming-arcade", Subtitle = "Tabletop bartop arcade cabinets & Game Boys.", IconEmoji = "👾", DisplayOrder = 10, Subcategories = new() { "Anbernic Portable Handhelds", "Miyoo Mini Plus Retro Players", "Tabletop Arcade 2-Player Machines" } },
                new() { Id = "gm_11", Name = "Game Projectors", Slug = "game-projector", Subtitle = "Ultra-low latency 120Hz gaming projectors.", IconEmoji = "📽️", DisplayOrder = 11, Subcategories = new() { "Full HD Low-Lag LED Projectors", "4K HDR Smart Gaming Projectors", "Portable Battery Camping Projectors" } },
                new() { Id = "gm_12", Name = "Controllers & Gamepads", Slug = "controllers-and-gamepads", Subtitle = "Hall-effect wireless gamepads for PC & phone.", IconEmoji = "🎮", DisplayOrder = 12, Subcategories = new() { "Hall Effect Anti-Drift Wireless Gamepads", "Mobile Phone Telescopic Controllers", "Fight Sticks for Fighting Games" } }
            }
        };

        // 15. SPORTS HUB (12 categories)
        registry.Hubs["sports-hub"] = new CategoryExploreHubDto
        {
            HubSlug = "sports-hub",
            HubName = "Sports Hub",
            IconEmoji = "⚽",
            Hero = new CategoryExploreHeroDto
            {
                HeroTitle = "Sports & Fitness Hub",
                HeroSubtitle = "Tournament sports gear, fitness equipment, athletic apparel & workout kits.",
                HeroPillText = "CAMPUS ATHLETE"
            },
            Categories = new List<CategoryExploreItemDto>
            {
                new() { Id = "sp_1", Name = "Cricket", Slug = "cricket", Subtitle = "Bats, balls, pads & full match kits.", IconEmoji = "🏏", DisplayOrder = 1, Subcategories = new() { "English & Kashmir Willow Bats", "Leather & Tennis Match Balls", "Batting Legguards & Gloves", "Helmets & Safety Guards", "Complete Cricket Wheelie Kits" } },
                new() { Id = "sp_2", Name = "Football", Slug = "football", Subtitle = "FIFA certified balls, cleats & shin guards.", IconEmoji = "⚽", DisplayOrder = 2, Subcategories = new() { "FIFA Certified Match & Training Balls", "Firm Ground & Turf Football Cleats", "Shin Guards & Goalkeeper Gloves", "Team Bibs & Training Agility Cones" } },
                new() { Id = "sp_3", Name = "Badminton", Slug = "badminton", Subtitle = "Carbon rackets, shuttlecocks & grips.", IconEmoji = "🏸", DisplayOrder = 3, Subcategories = new() { "High-Modulus Carbon Rackets", "Feather & Nylon Shuttlecocks", "Non-Marking Court Shoes", "Racket Kit Bags & Grip Tapes" } },
                new() { Id = "sp_4", Name = "Gym & Fitness", Slug = "gym-fitness", Subtitle = "Dumbbells, resistance bands & pull-up bars.", IconEmoji = "🏋️", DisplayOrder = 4, Subcategories = new() { "Adjustable Dumbbells & Kettlebells", "11-Piece Workout Resistance Bands", "Doorway Heavy-Duty Pull-Up Bars", "High-Density Foam Yoga Exercise Mats" } },
                new() { Id = "sp_5", Name = "Basketball & Volleyball", Slug = "basketball-volleyball", Subtitle = "Official size 7 balls, nets & knee pads.", IconEmoji = "🏀", DisplayOrder = 5, Subcategories = new() { "Official Size 7 Indoor/Outdoor Basketballs", "Tournament Touch Volleyballs", "Thick Sponge Protective Knee Pads", "Ball Pumps & Pressure Gauges" } },
                new() { Id = "sp_6", Name = "Tennis & Table Tennis", Slug = "tennis-table-tennis", Subtitle = "Graphite rackets, ping pong paddles & balls.", IconEmoji = "🎾", DisplayOrder = 6, Subcategories = new() { "Pro Graphite Tennis Rackets", "3-Star ITTF Table Tennis Paddles", "Pressure Tennis Balls", "Portable Retractable Ping Pong Nets" } },
                new() { Id = "sp_7", Name = "Sports Footwear", Slug = "sports-footwear", Subtitle = "Running trainers, turf shoes & court sneakers.", IconEmoji = "👟", DisplayOrder = 7, Subcategories = new() { "Road & Campus Running Shoes", "Turf Football & Cricket Spikes", "Non-Marking Indoor Badminton Shoes", "Trail Hiking & Walking Shoes" } },
                new() { Id = "sp_8", Name = "Athletic Wear", Slug = "athletic-wear", Subtitle = "Quick-dry jerseys, compression shorts & track pants.", IconEmoji = "🎽", DisplayOrder = 8, Subcategories = new() { "Quick-Dry Moisture-Wicking T-Shirts", "Compression Tights & Base Layers", "Training Track Pants & Joggers", "Sports Bras & Workout Tank Tops" } },
                new() { Id = "sp_9", Name = "Swimming", Slug = "swimming", Subtitle = "Anti-fog goggles, silicone caps & earplugs.", IconEmoji = "🏊", DisplayOrder = 9, Subcategories = new() { "UV-Protected Anti-Fog Swimming Goggles", "Durable Silicone Swim Caps", "Quick-Dry Microfiber Pool Towels", "Waterproof Swimming Backpacks" } },
                new() { Id = "sp_10", Name = "Sports Bags", Slug = "sports-bags", Subtitle = "Kit bags, boot compartments & gym duffles.", IconEmoji = "🎒", DisplayOrder = 10, Subcategories = new() { "Gym Duffle Bags with Shoe Compartment", "Multipurpose Sports Equipment Backpacks", "Racket Dual-Compartment Bags" } },
                new() { Id = "sp_11", Name = "Yoga & Recovery", Slug = "yoga-recovery", Subtitle = "Foam rollers, massage guns & stretch blocks.", IconEmoji = "🧘", DisplayOrder = 11, Subcategories = new() { "Deep Tissue Percussion Massage Guns", "High-Density Muscle Foam Rollers", "EVA Yoga Blocks & Stretch Straps", "Acupressure Foot Massage Mats" } },
                new() { Id = "sp_12", Name = "Outdoor & Trekking", Slug = "outdoor-trekking", Subtitle = "Trekking poles, hydration packs & compasses.", IconEmoji = "⛺", DisplayOrder = 12, Subcategories = new() { "Shock-Absorbing Carbon Trekking Poles", "2L Hydration Bladder Backpacks", "LED Rechargeable Headlamps", "Compact Pocket Compasses & Whistles" } }
            }
        };

        return registry;
    }
}
