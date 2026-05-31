package com.taller.torqappointments.data.repository

import com.google.gson.Gson
import com.taller.torqappointments.data.api.*

sealed class Result<out T> {
    data class Success<T>(val data: T) : Result<T>()
    data class Error(val message: String) : Result<Nothing>()
}

class AppRepository {

    private val api = RetrofitClient.apiService
    private val gson = Gson()

    var sessionToken: String? = null
        private set
    var currentCustomer: CustomerData? = null
        private set
    var currentVehicles: List<VehicleData> = emptyList()
        private set

    private var savedNif: String? = null

    private fun parseError(errorBody: okhttp3.ResponseBody?): String {
        return try {
            val error = gson.fromJson(errorBody?.string(), ErrorResponse::class.java)
            error.message ?: "Unknown error"
        } catch (e: Exception) {
            "Connection error"
        }
    }

    suspend fun requestOtp(nif: String, email: String): Result<OtpResponse> {
        return try {
            savedNif = nif
            val response = api.requestOtp(OtpRequest(nif, email))
            if (response.isSuccessful) {
                Result.Success(response.body()!!)
            } else {
                Result.Error(parseError(response.errorBody()))
            }
        } catch (e: Exception) {
            Result.Error("Could not connect")
        }
    }

    suspend fun verifyOtp(otpCode: String): Result<VerifyOtpResponse> {
        val nif = savedNif ?: return Result.Error("Session data lost")

        return try {
            val response = api.verifyOtp(VerifyOtpRequest(nif, otpCode))
            if (response.isSuccessful) {
                val data = response.body()!!
                sessionToken = data.sessionToken
                currentCustomer = data.customer
                currentVehicles = data.vehicles
                Result.Success(data)
            } else {
                Result.Error(parseError(response.errorBody()))
            }
        } catch (e: Exception) {
            Result.Error("Could not connect")
        }
    }

    suspend fun getAppointments(): Result<List<AppointmentData>> {
        val token = sessionToken ?: return Result.Error("Session not started")

        return try {
            val response = api.getAppointments("Bearer $token")
            if (response.isSuccessful) {
                Result.Success(response.body() ?: emptyList())
            } else if (response.code() == 401) {
                Result.Error("Session expired")
            } else {
                Result.Error(parseError(response.errorBody()))
            }
        } catch (e: Exception) {
            Result.Error("Could not connect")
        }
    }

    suspend fun createAppointment(vehicleId: Int, scheduledAt: String, description: String?): Result<AppointmentData> {
        val token = sessionToken ?: return Result.Error("Session not started")

        return try {
            val response = api.createAppointment(
                "Bearer $token",
                CreateAppointmentRequest(vehicleId, scheduledAt, description)
            )
            if (response.isSuccessful) {
                Result.Success(response.body()!!)
            } else if (response.code() == 401) {
                Result.Error("Session expired")
            } else {
                Result.Error(parseError(response.errorBody()))
            }
        } catch (e: Exception) {
            Result.Error("Could not connect")
        }
    }

    suspend fun deleteAppointment(appointmentId: Int): Result<Unit> {
        val token = sessionToken ?: return Result.Error("Session not started")

        return try {
            val response = api.deleteAppointment("Bearer $token", appointmentId)
            if (response.isSuccessful) {
                Result.Success(Unit)
            } else if (response.code() == 401) {
                Result.Error("Session expired")
            } else {
                Result.Error(parseError(response.errorBody()))
            }
        } catch (e: Exception) {
            Result.Error("Could not connect")
        }
    }

    suspend fun getUnavailableTimes(date: String): Result<List<String>> {
        val token = sessionToken ?: return Result.Error("Session not started")

        return try {
            val response = api.getUnavailableTimes("Bearer $token", date)
            if (response.isSuccessful) {
                Result.Success(response.body() ?: emptyList())
            } else if (response.code() == 401) {
                Result.Error("Session expired")
            } else {
                Result.Error(parseError(response.errorBody()))
            }
        } catch (e: Exception) {
            Result.Error("Could not connect")
        }
    }

    fun clearSession() {
        sessionToken = null
        currentCustomer = null
        currentVehicles = emptyList()
        savedNif = null
    }
}
