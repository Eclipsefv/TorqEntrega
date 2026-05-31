package com.taller.torqappointments.data.api

import com.google.gson.annotations.SerializedName

data class OtpRequest(
    val nif: String,
    val email: String
)

data class VerifyOtpRequest(
    val nif: String,
    val otpCode: String
)

data class CreateAppointmentRequest(
    val vehicleId: Int,
    val scheduledAt: String,
    val description: String?
)

data class OtpResponse(
    val message: String,
    val maskedEmail: String?
)

data class VerifyOtpResponse(
    val sessionToken: String,
    val customer: CustomerData,
    val vehicles: List<VehicleData>
)

data class CustomerData(
    val id: Int,
    val name: String,
    val nif: String,
    val email: String?
)

data class VehicleData(
    val id: Int,
    val plate: String,
    val brand: String?,
    val model: String?,
    val year: Int?
)

data class AppointmentData(
    val id: Int,
    val scheduledAt: String,
    val estimatedTimeMin: Int?,
    val description: String?,
    val status: String,
    val vehicle: VehicleData?,
    val createdAt: String?,
    val updatedAt: String?
)

data class ErrorResponse(
    val message: String?,
    val error: String?
)
