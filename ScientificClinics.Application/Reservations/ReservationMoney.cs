using Microsoft.EntityFrameworkCore;
using ScientificClinics.Domain.Entities;
using ScientificClinics.Infrastructure;
using ScientificClinics.Web.Helpers;

namespace ScientificClinics.Application.Reservations
{
    /// <summary>
    /// Every money movement. Each one is a transaction made of conditional SQL updates: the booking row is moved only
    /// if it is still in the state that was read, and a balance is debited only if it covers the amount. A second click
    /// or a parallel request therefore matches no row and moves nothing. Every balance update also renews the user's
    /// ConcurrencyStamp, so a profile save that read the old balance fails instead of writing it back.
    /// </summary>
    internal static class ReservationMoney
    {
        public static async Task<bool> HoldAsync(this ApplicationDbContext db, string userId, decimal amount)
        {
            if (amount < 0) return false;
            string stamp = Guid.NewGuid().ToString();
            return await db.Users.Where(u => u.Id == userId && (u.Balance ?? 0m) >= amount)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(u => u.Balance, u => (u.Balance ?? 0m) - amount)
                    .SetProperty(u => u.HoldingBalance, u => (u.HoldingBalance ?? 0m) + amount)
                    .SetProperty(u => u.ConcurrencyStamp, stamp)) == 1;
        }

        private static async Task<bool> TakeHoldAsync(ApplicationDbContext db, string userId, decimal amount, bool backToBalance)
        {
            if (amount < 0) return false;
            string stamp = Guid.NewGuid().ToString();
            decimal back = backToBalance ? amount : 0m;
            return await db.Users.Where(u => u.Id == userId && (u.HoldingBalance ?? 0m) >= amount)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(u => u.HoldingBalance, u => (u.HoldingBalance ?? 0m) - amount)
                    .SetProperty(u => u.Balance, u => (u.Balance ?? 0m) + back)
                    .SetProperty(u => u.ConcurrencyStamp, stamp)) == 1;
        }

        private static async Task<bool> CreditAsync(ApplicationDbContext db, string userId, decimal amount)
        {
            string stamp = Guid.NewGuid().ToString();
            return await db.Users.Where(u => u.Id == userId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(u => u.Balance, u => (u.Balance ?? 0m) + amount)
                    .SetProperty(u => u.ConcurrencyStamp, stamp)) == 1;
        }

        private static async Task<bool> TransferAsync(ApplicationDbContext db, string fromId, string toId, decimal amount)
        {
            if (amount < 0) return false;
            string stamp = Guid.NewGuid().ToString();
            bool debited = await db.Users.Where(u => u.Id == fromId && (u.Balance ?? 0m) >= amount)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(u => u.Balance, u => (u.Balance ?? 0m) - amount)
                    .SetProperty(u => u.ConcurrencyStamp, stamp)) == 1;
            return debited && await CreditAsync(db, toId, amount);
        }

        /// <summary>Open booking (as read) to Cancelled; a held amount goes back to the patient.</summary>
        public static async Task<bool> CancelAsync(this ApplicationDbContext db, ClinicReservation read, bool? approved, bool unlessComplained = false)
        {
            int id = read.Id;
            bool? approvedAsRead = read.Approved;
            MoneyState money = read.MoneyState;
            MoneyState moneyAfter = money == MoneyState.Held ? MoneyState.Returned : money;

            await using var transaction = await db.Database.BeginTransactionAsync();
            int moved = await db.clinicReservation
                .Where(r => r.Id == id && r.ClinicReservationStatus == ConstentData.ClinicReservationStatus.Pending
                            && r.Approved == approvedAsRead && r.MoneyState == money
                            && (!unlessComplained || r.PatientComplaints == null || r.PatientComplaints == ""))
                .ExecuteUpdateAsync(s => s
                    .SetProperty(r => r.ClinicReservationStatus, ConstentData.ClinicReservationStatus.Cancelled)
                    .SetProperty(r => r.Approved, approved)
                    .SetProperty(r => r.MoneyState, moneyAfter)
                    .SetProperty(r => r.IsPaid, false));
            if (moved != 1) return false;   // disposing the transaction rolls it back
            if (money == MoneyState.Held && !await TakeHoldAsync(db, read.PatientUserId, read.FeesConsultationTimeinMinutes, backToBalance: true))
                return false;
            await transaction.CommitAsync();
            return true;
        }

        /// <summary>Accepted booking to Completed; the provider is paid. A patient complaint stops everyone but an admin.</summary>
        public static async Task<bool> CompleteAsync(this ApplicationDbContext db, ClinicReservation read, string providerId, bool byAdmin)
        {
            int id = read.Id;
            MoneyState money = read.MoneyState;
            decimal fees = read.FeesConsultationTimeinMinutes;

            await using var transaction = await db.Database.BeginTransactionAsync();
            int moved = await db.clinicReservation
                .Where(r => r.Id == id && r.ClinicReservationStatus == ConstentData.ClinicReservationStatus.Pending
                            && r.Approved == true && r.MoneyState == money
                            && (byAdmin || r.PatientComplaints == null || r.PatientComplaints == ""))
                .ExecuteUpdateAsync(s => s
                    .SetProperty(r => r.ClinicReservationStatus, ConstentData.ClinicReservationStatus.Confirmed)
                    .SetProperty(r => r.MoneyState, MoneyState.Released)
                    .SetProperty(r => r.IsPaid, true));
            if (moved != 1) return false;

            bool paid = money switch
            {
                MoneyState.Held => await TakeHoldAsync(db, read.PatientUserId, fees, backToBalance: false) && await CreditAsync(db, providerId, fees),
                // Booked before holds existed: charge now.
                MoneyState.None => await TransferAsync(db, read.PatientUserId, providerId, fees),
                _ => false
            };
            if (!paid) return false;
            await transaction.CommitAsync();
            return true;
        }

        /// <summary>Completed and paid booking: the money goes from the provider back to the patient, once.</summary>
        public static async Task<bool> RefundAsync(this ApplicationDbContext db, ClinicReservation read, string providerId)
        {
            int id = read.Id;
            await using var transaction = await db.Database.BeginTransactionAsync();
            int moved = await db.clinicReservation
                .Where(r => r.Id == id && r.ClinicReservationStatus == ConstentData.ClinicReservationStatus.Confirmed
                            && r.MoneyState == MoneyState.Released)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(r => r.MoneyState, MoneyState.Refunded)
                    .SetProperty(r => r.IsPaid, false));
            if (moved != 1) return false;
            if (!await TransferAsync(db, providerId, read.PatientUserId, read.FeesConsultationTimeinMinutes)) return false;
            await transaction.CommitAsync();
            return true;
        }
    }
}
