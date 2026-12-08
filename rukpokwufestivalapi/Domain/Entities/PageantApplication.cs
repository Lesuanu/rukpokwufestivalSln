// Domain/Entities/PageantApplication.cs
using Amazon.DynamoDBv2.DataModel;

namespace rukpokwufestivalapi.Domain.Entities
{
    [DynamoDBTable("PageantApplications")] // The table name in AWS
    public class PageantApplication
    {
        [DynamoDBHashKey]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        [DynamoDBGlobalSecondaryIndexHashKey("UserId-Index")]
        public string UserId { get; set; } = string.Empty;

        public string Category { get; set; } = string.Empty; // Mr or Miss Rukpokwu
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending";
        public int Age { get; set; } 
        public string Statement { get; set; } = string.Empty;
        public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
        public List<string> Images { get; set; } = new();

        // --- Added / Managed by Organizer & Public Voting ---
        //public bool IsApproved { get; set; } = false;          // True = visible on public Contestants page
        public int Votes { get; set; } = 0;
        public string? ContestantNumber { get; set; }
        public string? Title { get; set; }          // e.g. "Miss Rukpokwu Hopeful" or Stage Title
        public string? Hometown { get; set; }       // e.g. "Rukpokwu, Obio/Akpor"
        public string? Talent { get; set; }         // e.g. "Cultural Dance & Spoken Word"
        public string? Quote { get; set; }          // Personal motto / campaign quote
        public string? SocialHandle { get; set; }   // e.g. "@queen_ada"
        public string? Education { get; set; }      // e.g. "B.Sc. Mass Communication, UNIPORT"
        public List<string> Gallery { get; set; } = new();
        public bool IsFeatured { get; set; } = false;      // True = featured on home page, False = not featured
        /*
         * Statuses:
         * - Pending: Application submitted, awaiting review
         * - Approved: Application approved by organizers
         * - Rejected: Application rejected by organizers
         * - Disqualified: Application disqualified due to rule violations
         * - Withdrawn: Applicant withdrew their application
         
        public bool Isfinalist { get; set; } = false;      // True = finalist, False = not a finalist
        public bool IsWinner { get; set; } = false;        // True = winner, False = not a winner
        public string? WinnerTitle { get; set; }     // e.g. "Miss Rukpokwu 2024"
        public bool IsDisqualified { get; set; } = false; // True = disqualified, False = not disqualified
        public string? DisqualificationReason { get; set; } // e.g. "Did not meet age requirements"
        public string? RejectionReason { get; set; } // e.g. "Incomplete application"
        public string? WithdrawalReason { get; set; } // e.g. "Withdrew due to personal reasons"
        public string? WithdrawalDate { get; set; } // e.g. "2024-06-15"
        public string? DisqualificationDate { get; set; } // e.g. "2024-06-15"
        public string? RejectionDate { get; set; } // e.g. "2024-06-15"
        public bool IsWithdrawn { get; set; } = false; // True = withdrawn, False = not withdrawn
        public bool IsDisqualified { get; set; } = false; // True = disqualified, False = not disqualified
        public bool IsRejected { get; set; } = false; // True = rejected, False = not rejected
        public bool IsApproved { get; set; } = false; // True = approved, False = not approved*/
        public bool IsFinalist { get; set; } = false;      // True = top finalist
        public bool IsWinner { get; set; } = false;        // True = crowned winner
        public string? WinnerTitle { get; set; }           // e.g. "Miss Rukpokwu 2026"
        public string? RejectionReason { get; set; }
        public string? RejectionDate { get; set; }
        public string? DisqualificationReason { get; set; }
        public string? DisqualificationDate { get; set; }

        public string? WithdrawalReason { get; set; }
        public string? WithdrawalDate { get; set; }



    }
}